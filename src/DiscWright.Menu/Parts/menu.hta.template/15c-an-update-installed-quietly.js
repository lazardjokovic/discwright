// An update installed quietly: the page's part.
//
// Pressing Update on a game whose patches the disc says can be run this way
// opens no window of GOG's. The patches are started one after the other
// saying nothing, the game's bar shows how far the whole update is from
// what each patch writes into its log, and what GOG says of the game's
// version says whether each one took. Everything that
// decides and every word is in menu.js under "An update installed quietly".
// What is here starts and draws.
var updateQuietly = {
    running: false,
    game: null,
    name: "",           // the game's name
    to: "",             // the version the button says it goes to
    chain: [],
    from: "",           // the folder the patches are run from
    at: 0,              // which patch is running, from nought
    first: 0,           // which was run first
    knew: false,        // whether the names said where to begin
    applied: 0,
    last: "",
    run: "",            // where this patch is
    exe: "",
    job: null,
    before: null,       // what GOG said of every game's version before this patch
    read: 0,
    total: 0,           // the steps of every patch that is run, or 0 for a bar with no figure
    log: "",            // where this patch writes what it is doing
    steps: 0,           // how many steps this patch has taken
    percent: -1,
    samples: []         // the steps taken at each look, for how long is left
};

// The whole chain, begun at the patch that is for the game as it is. from
// is the disc, or the copy the patches were fetched to.
function updateTheGameQuietly(game, chain, from) {
    var to = whereAnUpdateGoesTo(whatTheUpdateButtonSays(game.addOns || []));
    var begins = whereAQuietUpdateBegins(chain, theVersionInstalledOf(theGamesGogKnows(), game.match || game.name));

    // Already where the last patch ends: nothing is run and nothing asked.
    if (begins === chain.length) {
        sayUnderneath(aGameAlreadyUpdatedSays(game.name, to));
        return;
    }

    updateQuietly.game = game;
    updateQuietly.name = game.name;
    updateQuietly.to = to;
    updateQuietly.chain = chain;
    updateQuietly.from = from;
    updateQuietly.knew = begins >= 0;
    updateQuietly.at = begins >= 0 ? begins : 0;
    updateQuietly.first = updateQuietly.at;
    updateQuietly.applied = 0;
    updateQuietly.last = "";
    updateQuietly.total = theStepsAQuietUpdateTakes(chain, updateQuietly.first);
    updateQuietly.percent = -1;
    updateQuietly.samples = [];

    if (!startTheNextPatch()) {
        return;
    }

    updateQuietly.running = true;

    // Every add-on's button is held until the update has gone, and the
    // game's own, as they are for an add-on installed quietly.
    addOnRunning = { game: game, which: -1, name: whatTheUpdateButtonSays(game.addOns || []) };
    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    document.getElementById("doIt").parentNode.className = "btn next dead";
    theUninstallButtonIsLookedAtAgain();
    withdrawTheCopysOffer();
    showAddOnsOf(game);
    drawTheQuietUpdate(0, 0);
}

// One patch started as one of the menu's own hidden jobs. False, with the
// reason said, when its file is not where the disc says.
function startTheNextPatch() {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var patch = updateQuietly.chain[updateQuietly.at];
    var where = String(onTheDisc(updateQuietly.from, patch.runs)).split("/").join(BACKSLASH);
    var wrong = whyAQuietInstallerCannotStart(
        patch.name, where, 0, function (path) { return files.FileExists(path); },
        function (exe) { return installerIsRunning(exe); });

    if (wrong) {
        alert(wrong);
        return false;
    }

    updateQuietly.run = where;
    updateQuietly.exe = where.split(BACKSLASH).pop();
    updateQuietly.before = theVersionsGogHas(theGamesGogKnows());
    updateQuietly.log = updateQuietly.total > 0 ? whereAPatchsLogGoes() : "";
    updateQuietly.job = startAJob(theQuietPatchCommand(where, updateQuietly.log));
    updateQuietly.read = 0;
    updateQuietly.steps = 0;
    window.setTimeout(lookAtTheQuietUpdate, 1000);

    return true;
}

function drawTheQuietUpdate(workers, read) {
    drawAQuietInstall(whatAQuietUpdateSays(
        updateQuietly.name,
        updateQuietly.at - updateQuietly.first,
        updateQuietly.knew ? updateQuietly.chain.length - updateQuietly.first : updateQuietly.chain.length,
        workers, read, updateQuietly.percent,
        howLongAQuietInstallHasLeft(updateQuietly.samples, updateQuietly.total, 100)));
}

// How far the whole update is, from what this patch's log says and the
// patches that have gone.
function lookAtThePatchsLog() {
    var seen = theStepsInAPatchsLog(aPatchsLogSoFar(updateQuietly.log));
    var done;

    if (seen > updateQuietly.steps) {
        updateQuietly.steps = seen;
    }

    done = theStepsOfThePatchesBefore(updateQuietly.chain, updateQuietly.first, updateQuietly.at) + updateQuietly.steps;
    updateQuietly.samples.push({ at: (new Date()).getTime(), read: done });
    updateQuietly.percent = howFarAQuietUpdateIs(done, updateQuietly.total, seen >= 0, updateQuietly.percent);
}

function lookAtTheQuietUpdate() {
    var doing;

    if (jobIsDone(updateQuietly.job)) {
        theQuietPatchIsOver(jobCode(updateQuietly.job));
        return;
    }

    doing = whatAQuietInstallerIsDoing(updateQuietly.exe);

    if (doing.read > updateQuietly.read) {
        updateQuietly.read = doing.read;
    }

    if (updateQuietly.total > 0) {
        lookAtThePatchsLog();
    }

    drawTheQuietUpdate(doing.workers, updateQuietly.read);
    window.setTimeout(lookAtTheQuietUpdate, 1000);
}

// One patch has gone: the next is started, or the update is over.
function theQuietPatchIsOver(code) {
    var left = whatAQuietPatchLeft(
        gogHasRegisteredSomethingSince(updateQuietly.before, theVersionsGogHas(theGamesGogKnows())),
        code, updateQuietly.read, thereIsNo(updateQuietly.run, false));
    var wasTheLast = updateQuietly.at === updateQuietly.chain.length - 1;

    forgetAPatchsLog(updateQuietly.log);
    updateQuietly.last = left;

    if (left === "applied") {
        updateQuietly.applied++;
    }

    if (!wasTheLast && aQuietUpdateGoesOn(left, updateQuietly.knew)) {
        updateQuietly.at++;

        if (startTheNextPatch()) {
            drawTheQuietUpdate(0, 0);
            return;
        }
    }

    theQuietUpdateIsOver(left === "applied" && wasTheLast);
}

function theQuietUpdateIsOver(toTheEnd) {
    var game = updateQuietly.game;
    var left = whatAQuietUpdateLeft(
        updateQuietly.name, updateQuietly.to, updateQuietly.applied, toTheEnd, updateQuietly.last);
    var onScreen = gameAt(DISC.games, showing);
    var i;

    updateQuietly.running = false;
    addOnRunning = null;
    restoring.busy = false;
    restoring.installing = false;

    // After one that broke, the button opens GOG's own windows, which say
    // what is wrong in their own words.
    if (updateQuietly.last === "broke") {
        for (i = 0; i < updateQuietly.chain.length; i++) {
            updateQuietly.chain[i].quietFailed = true;
        }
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
