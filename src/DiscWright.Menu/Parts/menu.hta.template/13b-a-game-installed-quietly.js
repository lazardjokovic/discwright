// A game installed quietly: the page's part.
//
// Pressing Install on a game the disc says can be installed this way opens
// no window of GOG's. The page asks where the game goes, on the same install
// page a set uses, starts the installer saying nothing, and shows how far it
// is on the bar. Everything that decides, every word and every sum, is in
// menu.js under "A game installed quietly". What is here asks and draws.
var quietly = {
    asking: false,      // the install page on screen is this one's, not a set's
    running: false,
    game: null,
    run: "",            // the installer, where it is on the disc
    picked: "",         // the folder of games somebody picked, kept while the menu is open
    folder: "",         // where this game goes
    wasThere: false,    // whether that folder was there before the installer was started
    exe: "",
    job: null,
    read: 0,            // the most the installer has been seen to have read
    percent: 0,
    samples: []
};

// The page before the install: where it goes, and whether it fits.
function askWhereAGameGoes(game, run) {
    var wrong;

    quietly.game = game;
    quietly.run = String(run).split("/").join(BACKSLASH);
    wrong = whyItCannotStartQuietly();

    // Said before anybody is asked where it goes, and nothing is begun.
    if (wrong) {
        sayWhatIsWrong(wrong);
        return;
    }

    quietly.asking = true;

    // Worked out afresh for every game, so that the second game on a disc
    // follows the folder picked for the first.
    quietly.folder = whereAGameGoes(whereGamesGo(quietly.picked, theFoldersGogKeeps(), aGameCanGoOnTheDriveOf), game.name);
    showWhereAGameGoes();
}

function showWhereAGameGoes() {
    var is = whatTheDriveOfAFolderIs(quietly.folder);

    showItsOwnInstaller(quietly.game);
    drawWhereAGameGoes(quietly.game, thePageOfAnotherShops(aQuietInstallPageSays(
        quietly.game.name, quietly.folder, Number(quietly.game.needs) || 0, Number(quietly.game.bytes) || 0, is.free,
        whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready)), quietly.game));
}

// Draws the page that asks where a game goes, for a game installed quietly
// and for a folder of files alike: page is {headline, says, go, note, short}.
function drawWhereAGameGoes(game, page) {
    var name = aGamesNameAsWritten(DISC.look, game.name);

    document.getElementById("whereName").setAttribute("data-whole", name);
    document.getElementById("whereName").innerText = name;
    document.getElementById("whereName").style.textTransform = howAGamesNameIsWritten(DISC.look);
    document.getElementById("whereHeadline").innerText = page.headline;
    document.getElementById("whereSays").innerText = page.says;
    document.getElementById("whereGo").innerText = page.go;
    document.getElementById("whereNote").innerText = page.note;
    document.getElementById("whereGo").className = "btn next" + (page.short || checking ? " dead" : "");

    document.getElementById("gameScreen").style.display = "none";
    document.getElementById("stillWanted").style.display = "none";
    document.getElementById("whereScreen").style.display = "block";
    keepTheHeadingsShort();

    fitTheWordsOf(document.getElementById("whereGo"));
    fitTheWordsOf(document.getElementById("whereChange"));
    fitTheWordsOf(document.getElementById("whereCancel"));
    makeRoomForWhatIsAsked();
}

// Back to the game's own screen, as it was.
function hideWhereAGameGoes() {
    quietly.asking = false;
    showItsOwnInstaller(null);
    putAwayWhatWasAsked();
    document.getElementById("gameScreen").style.display = "block";
    document.getElementById("stillWanted").style.display = "block";
    fitThePanel();
}

// Install, on the page: the folder shown is the answer.
function quietGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    hideWhereAGameGoes();
    installItQuietly();
}

// Change folder: Windows' own picker. A folder named after the game is made
// inside whatever is picked, and the picker says so.
function quietChange() {
    var picked = pickAFolder("Where should " + quietly.game.name + " go? A folder named "
        + folderNameFor(quietly.game.name) + " is made inside the one you pick.");

    if (!picked) {
        return;
    }

    quietly.picked = theFolderOfGamesPicked(picked, quietly.game.name);
    quietly.folder = whereAGameGoes(quietly.picked, quietly.game.name);
    showWhereAGameGoes();
}

// Cancel: nothing was started, and the next press asks again.
function quietCancel() {
    hideWhereAGameGoes();
}

// Started as one of the menu's own hidden jobs, the way a set's copying is,
// and not with startIt. Measured on 16 December 2026: Windows read the whole
// 1.18 GB installer before letting it start, and whoever asked for it to
// start waited all that time. A job waits in a hidden cmd.exe instead, so the
// menu can still draw and say what is going on, and it brings back the
// number the installer left.
function installItQuietly() {
    // Asked again here: the disc may have been changed while the page asking
    // where the game goes was up.
    var wrong = whyItCannotStartQuietly();

    if (wrong) {
        sayWhatIsWrong(wrong);
        return;
    }

    // Seen before anything is started, so that an install that breaks can
    // be told what in the folder is its own.
    quietly.wasThere = new ActiveXObject("Scripting.FileSystemObject").FolderExists(quietly.folder);

    if (isFromAnotherShop(quietly.game)) {
        anInstallerIsAboutToStart();
    } else {
        // What this one brings is this game. The menu may still be looking
        // for one whose installer closed a moment ago, and the only thing
        // new on the machine was taken for that: Play started this game from
        // the other's button, and Uninstall removed it.
        elsewhere.looking++;
    }

    quietly.exe = quietly.run.split(BACKSLASH).pop();
    quietly.job = startAJob(theQuietCommand(quietly.run, quietly.folder));
    quietly.running = true;
    quietly.read = 0;
    quietly.percent = 0;
    quietly.samples = [];

    aQuietInstallHoldsThePage();
    drawAQuietInstall(whatAQuietInstallSays(quietly.game.name, 0, 0, 0, false, ""));
    window.setTimeout(lookAtTheQuietInstall, 1000);
}

// Held the way an installer that is watched holds the page: no second
// installer from another game's button, and no Back on a set.
function aQuietInstallHoldsThePage() {
    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    sayOnTheBigButton("Installing\u2026");
    document.getElementById("doIt").parentNode.className = "btn next dead";
}

// Takes away what an install that broke had copied, when the menu may, and
// answers what became of it: "removed", "there", or nothing when there was
// nothing. folder is where the game was going, and wasThere whether that
// folder was there before anything was started. ended is whether an
// uninstaller in the folder says that the installer got to its end, which a
// folder of files copied from an installed game cannot be asked.
function removeWhatABrokenInstallLeft(folder, wasThere, ended) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var does = whatIsDoneWithWhatABrokenInstallLeft(
        folder, wasThere, files.FolderExists(folder), !!ended && anUninstallerIsIn(files, folder));

    if (does === "nothing") {
        return "";
    }

    if (does === "keep") {
        return "whole";
    }

    if (does === "remove") {
        try {
            files.DeleteFolder(withoutTheLastSlash(folder), true);
        } catch (wouldNotGo) {
        }
    }

    return files.FolderExists(folder) ? "there" : "removed";
}

// Whether GOG's uninstaller is at the top of a folder, whatever its number.
function anUninstallerIsIn(files, folder) {
    var each;

    try {
        for (each = new Enumerator(files.GetFolder(folder).Files); !each.atEnd(); each.moveNext()) {
            if (/^unins[0-9]+[.]exe$/i.test(String(each.item().Name))) {
                return true;
            }
        }
    } catch (cannotLook) {
        // Not knowing is not a reason to delete.
        return true;
    }

    return false;
}

// Whether the installer and every part of it are where the disc said, in
// words when one is not.
function whyItCannotStartQuietly() {
    var files = new ActiveXObject("Scripting.FileSystemObject");

    return whyAQuietInstallerCannotStart(
        quietly.game.name, quietly.run, quietly.game.parts,
        function (path) { return files.FileExists(path); },
        function (exe) { return installerIsRunning(exe); });
}

// The bar and the line under it. A bar of -1 is a full, dim bar: something
// is going on, and no figure is claimed for it.
function drawAQuietInstall(now) {
    var bar = document.getElementById("restoreBar");
    var filled = document.getElementById("restoreBarIn");

    // On a set this is the end of one bar that began with the first disc.
    now = aSetsQuietInstallAsOne(now);

    bar.style.display = "block";
    filled.style.width = (now.bar < 0 ? 100 : Math.max(0, Math.min(100, now.bar))) + "%";
    filled.style.filter = now.bar < 0 ? "alpha(opacity=40)" : "";
    sayUnderneath(now.says);
}

function lookAtTheQuietInstall() {
    var doing = whatAQuietInstallerIsDoing(quietly.exe);
    var bytes = Number(quietly.game.bytes) || 0;
    var reads = Number(quietly.game.reads) || 0;
    var now;

    if (jobIsDone(quietly.job)) {
        theQuietInstallIsOver(jobCode(quietly.job));
        return;
    }

    if (doing.read > quietly.read) {
        quietly.read = doing.read;
    }

    quietly.samples.push({ at: (new Date()).getTime(), read: quietly.read });
    quietly.percent = howFarAQuietInstallIs(quietly.read, bytes, reads, quietly.percent);

    quietly.timeLeft = howLongAQuietInstallHasLeft(quietly.samples, bytes, reads);
    now = whatAQuietInstallSays(
        quietly.game.name, doing.workers, quietly.read, quietly.percent,
        theReadingOfAQuietInstallIsOver(quietly.samples, bytes, reads), quietly.timeLeft);
    quietly.percent = howFarAQuietInstallIsKept(quietly.percent, now);
    drawAQuietInstall(now);
    window.setTimeout(lookAtTheQuietInstall, 1000);
}

function theQuietInstallIsOver(code) {
    var game = quietly.game, went = "";
    // Under another name than the disc's, or not in GOG's list at all: asked
    // by the folder it was told to go in. The installer's number is not
    // asked: Stronghold Crusader HD's says it failed when the game is whole.
    var installed = isInstalled(game)
        || (!aQuietInstallNeverBegan(code, quietly.read)
            && anUninstallerIsIn(new ActiveXObject("Scripting.FileSystemObject"), quietly.folder)
            && aGameIsFoundByItsFolder(game, quietly.folder))
        // Not when Windows was told No: a copy from somewhere else, called the
        // same, was then said to be what had just been installed.
        || (!aQuietInstallNeverBegan(code, quietly.read) && (went = whereAnotherShopsWentQuietly(game)) !== "");
    var broke = !installed && !aQuietInstallNeverBegan(code, quietly.read);
    var discOut = !installed && thereIsNo(quietly.run, false);
    var remains = broke ? whatIsLeftOfTheGame(game, code) : "";
    var left = whatAQuietInstallLeft(game.name, installed, code, quietly.folder, quietly.read, remains, discOut);
    var now = gameAt(DISC.games, showing);

    quietly.running = false;
    restoring.busy = false;
    restoring.installing = false;
    aSetIsDoneAsOne();

    // After one that broke, the next Install is GOG's own window.
    if (aQuietInstallFailedForGood(left.installed, code, quietly.read, discOut)) {
        game.quietFailed = true;
    }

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
    sayUnderneath(went || saidOfAnotherShops(left.says, game, installed ? null : code, remains));
    fitTheAddOns();

    // On a set, what was copied off the discs to install it from is removed
    // by itself once the game is installed, and offered back when it is not
    // removed.
    if (now === game) {
        theSetsCopyAfterAQuietInstall(game, left.installed);
    }
}
