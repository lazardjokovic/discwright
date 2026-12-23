// An add-on installed quietly: the page's part.
//
// Pressing the button of an add-on the disc says can be installed this way
// opens no window of GOG's. The installer is started saying nothing, the
// game's bar shows how far it is, and what GOG registered says whether it
// is installed. Everything that decides, every word and every sum, is in
// menu.js under "An add-on installed quietly". What is here starts and draws.
var addOnQuietly = {
    running: false,
    game: null,
    addOn: null,
    name: "",           // what its button says
    run: "",            // where its installer is
    exe: "",
    job: null,
    before: null,       // what GOG had registered before it was started
    read: 0,
    percent: 0,
    samples: []
};

// Started as one of the menu's own hidden jobs, as a game's quiet installer
// is, and for the same reason. game and which say whose button it is, name
// what that button says, and run where its installer is.
function installTheAddOnQuietly(game, which, addOn, name, run) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var where = String(run).split("/").join(BACKSLASH);
    var wrong = whyAQuietInstallerCannotStart(
        name, where, addOn.bins, function (path) { return files.FileExists(path); },
        function (exe) { return installerIsRunning(exe); });

    // Said before anything is started: with a part missing GOG's installer
    // puts up a box of its own and waits on it for ever.
    if (wrong) {
        alert(wrong);
        return;
    }

    addOnQuietly.game = game;
    addOnQuietly.addOn = addOn;
    addOnQuietly.name = name;
    addOnQuietly.run = where;
    addOnQuietly.exe = where.split(BACKSLASH).pop();
    addOnQuietly.before = whatGogHasRegistered();
    addOnQuietly.job = startAJob(theQuietAddOnCommand(where));
    addOnQuietly.running = true;
    addOnQuietly.read = 0;
    addOnQuietly.percent = 0;
    addOnQuietly.samples = [];

    // Every add-on's button is held until this one has gone, as they are
    // while an add-on's own window is open.
    addOnRunning = { game: game, which: which, name: name };

    // And the game's own button, the way a game's quiet install holds the
    // page: Play would close the menu on an install nobody could then see.
    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    document.getElementById("doIt").parentNode.className = "btn next dead";
    theUninstallButtonIsLookedAtAgain();
    withdrawTheCopysOffer();
    showAddOnsOf(game);
    drawAQuietInstall(whatAQuietInstallSays(name, 0, 0, 0, false, ""));
    window.setTimeout(lookAtTheQuietAddOn, 1000);
}

function lookAtTheQuietAddOn() {
    var doing = whatAQuietInstallerIsDoing(addOnQuietly.exe);
    var bytes = Number(addOnQuietly.addOn.bytes) || 0;
    var reads = Number(addOnQuietly.addOn.reads) || 0;
    var now;

    if (jobIsDone(addOnQuietly.job)) {
        theQuietAddOnIsOver(jobCode(addOnQuietly.job));
        return;
    }

    if (doing.read > addOnQuietly.read) {
        addOnQuietly.read = doing.read;
    }

    addOnQuietly.samples.push({ at: (new Date()).getTime(), read: addOnQuietly.read });
    addOnQuietly.percent = howFarAQuietInstallIs(addOnQuietly.read, bytes, reads, addOnQuietly.percent);

    now = whatAQuietInstallSays(
        addOnQuietly.name, doing.workers, addOnQuietly.read, addOnQuietly.percent,
        theReadingOfAQuietInstallIsOver(addOnQuietly.samples, bytes, reads),
        howLongAQuietInstallHasLeft(addOnQuietly.samples, bytes, reads));
    addOnQuietly.percent = howFarAQuietInstallIsKept(addOnQuietly.percent, now);
    drawAQuietInstall(now);
    window.setTimeout(lookAtTheQuietAddOn, 1000);
}

function theQuietAddOnIsOver(code) {
    var game = addOnQuietly.game;
    var discOut = thereIsNo(addOnQuietly.run, false);
    var left = whatAQuietAddOnLeft(
        addOnQuietly.name,
        gogHasRegisteredSomethingSince(addOnQuietly.before, whatGogHasRegistered()),
        code, addOnQuietly.read, discOut);
    var onScreen = gameAt(DISC.games, showing);

    addOnQuietly.running = false;
    addOnRunning = null;
    restoring.busy = false;
    restoring.installing = false;

    // After one that broke, its button opens GOG's own window.
    if (aQuietInstallFailedForGood(left.installed, code, addOnQuietly.read, discOut)) {
        addOnQuietly.addOn.quietFailed = true;
    }

    document.getElementById("restoreBar").style.display = "none";
    document.getElementById("restoreBarIn").style.filter = "";

    // Whichever game is on screen gets its buttons back, because all of
    // them were held.
    if (SET) {
        showTheSet(onScreen);
    } else {
        sayOnTheBigButton(whatTheBigButtonSays(onScreen));
        document.getElementById("doIt").parentNode.className = "btn next";
    }

    if (onScreen) {
        showAddOnsOf(onScreen);
    }

    sayUnderneath(left.says);
    fitTheAddOns();

    // It may have run from a copy, and one fetched for it alone has no
    // other moment at which it could be offered back.
    if (onScreen === game) {
        offerTheCopyThatIsThere(game);
    }
}
