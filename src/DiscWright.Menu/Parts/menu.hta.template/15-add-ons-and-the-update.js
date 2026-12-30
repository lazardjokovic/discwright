// The add-on whose installer is running, as { game, which, name }, or null.
// Which game as well as which button: on a disc of several, the first
// add-on of another game is not the one installing.
var addOnRunning = null;

// Whether an add-on or the update has to wait: one of them is installing, or
// a game is being uninstalled. Seen on the owner's PC, 23 December 2026: with
// GOG's uninstaller asking about saved games, Update could still be pressed,
// and would have patched a game on its way out.
function anAddOnHasToWait() {
    return addOnRunning !== null || uninstalling.running;
}

// One add-on that is not a patch. The patches have one button of their own.
function runTheAddOn(which) {
    var game = gameAt(DISC.games, showing);
    var others = theOtherAddOns(game ? (game.addOns || []) : []);
    var installed = isInstalled(game);

    // Dead in the page as well, but a dead button somebody clicks anyway is
    // still a click, and a patch run before its game half-applies to nothing
    // and leaves no sign that it did. And one at a time: a second press
    // while the first installer is still coming up started a second one.
    if (!whatAnAddOnRuns(others[which], installed, theDisc()) || anAddOnHasToWait()) {
        return;
    }

    // One run saying nothing is not started on a game that is running.
    // Asked before any disc is, so nothing is fetched for a press that
    // comes to nothing.
    if ((anAddOnInstallsQuietly(others[which]) || others[which].patches)
            && aRunningGameIsLeftAlone(game, whatTheAddOnButtonsSay([others[which].name], game.name)[0])) {
        return;
    }

    var from = whereTheyRunFrom(
        [others[which]],
        whatTheAddOnButtonsSay([others[which].name], game.name)[0],
        function () { runTheAddOn(which); });

    if (from === null) {
        return;
    }

    // Patches made of files are copied over the game, and nothing is run.
    if (others[which].patches) {
        var preview = whyNothingRuns();

        if (preview) {
            alert(preview);
            return;
        }

        putThePatchesOn(game, which, others[which].name, others[which].patches, from);
        return;
    }

    var what = whatAnAddOnRuns(others[which], installed, from);

    // One the disc says is GOG's is run saying nothing, with the game's bar.
    if (anAddOnInstallsQuietly(others[which])) {
        installTheAddOnQuietly(
            game, which, others[which], whatTheAddOnButtonsSay([others[which].name], game.name)[0], what);
        return;
    }

    var wrong = startIt(what, "");

    if (wrong) {
        alert(wrong);
        return;
    }

    watchTheAddOn(game, which, whatTheAddOnButtonsSay([others[which].name], game.name)[0], theFileOf(what));
}

// The menu says an add-on is installing, on its button and under the list,
// and holds every add-on's button until its installer has gone. The same
// watch the game's installer gets, for the same reason.
function watchTheAddOn(game, which, name, exeName) {
    var seen = false;
    var polls = 0;

    addOnRunning = { game: game, which: which, name: name };
    theUninstallButtonIsLookedAtAgain();
    withdrawTheCopysOffer();
    showAddOnsOf(game);
    sayWhichFolderToChoose(game, name);

    function look() {
        var running = installerIsRunning(exeName);

        polls++;

        if (running) {
            seen = true;
        }

        if (!whenTheInstallerIsDone(seen, running, polls)) {
            window.setTimeout(look, 2000);
            return;
        }

        addOnRunning = null;
        theUninstallButtonIsLookedAtAgain();

        // Whichever game is on screen gets its buttons back, because all of
        // them were held. The line is said only on the screen of the game
        // it is about: on a disc of several, somebody may have gone to
        // another meanwhile.
        var onScreen = gameAt(DISC.games, showing);

        if (onScreen) {
            showAddOnsOf(onScreen);
        }

        if (onScreen === game) {
            sayUnderneath(whatAnAddOnLeft(name));

            // It may have run from a copy, and one fetched for it alone
            // has no other moment at which it could be offered back.
            offerTheCopyThatIsThere(game);
        }
    }

    window.setTimeout(look, 2000);
}

// Where add-ons of the game on screen run from: the root to run them under,
// or null when this said or started something instead and nothing is to
// run yet.
//
// On a disc that stands alone that is the disc, and nothing more is asked.
// On a set it is the first of these that holds:
//
//   the copy    A game spread over discs is copied off them into a folder,
//               add-ons and all, and while that folder holds these they run
//               from it. Only there is an add-on whole whose installer is
//               on one disc and its parts on the next.
//   the disc    Every file of them is on the disc in the drive. Asked of
//               the drive and not of what this page believes is in it, so a
//               disc swapped by hand is found.
//   one disc    They are whole on one other disc: it says which, and to
//               press again with that one in.
//   fetched     They are spread over discs, or one was cut to fit, and no
//               copy is left to run from: after the game was installed and
//               its copy removed, or years later. They alone are copied off
//               their discs, and again() is called when they are all there.
function whereTheyRunFrom(addOns, name, again) {
    if (whyNothingRuns()) {
        return theDisc();
    }

    // One job at a time on the drive, and one installer at a time, on a
    // disc of any kind.
    if (restoring.busy || checking) {
        return null;
    }

    if (!SET) {
        return theDisc();
    }

    var files = new ActiveXObject("Scripting.FileSystemObject");
    var share = theShare();
    var paths = whatAddOnsAreMadeOf(addOns, SET.all, SET.joins);
    var found = whereAddOnsAreInTheSet(share, SET.all, SET.joins, paths);
    var onThisDisc = true;
    var i;

    // The list does not know them, so nothing here can say where they are.
    // As on any disc, then, and startIt says so if one is not there.
    if (!found.known) {
        return theDisc();
    }

    if (whereItIs() === "gathered"
            && setScan(found.rows, found.joins, 0, sizeOfUnder(files, theRestoreFolder())).complete) {
        return theRestoreFolder();
    }

    for (i = 0; i < paths.length; i++) {
        if (thereIsNo(onTheDisc(theDisc(), paths[i]), false)) {
            onThisDisc = false;
        }
    }

    if (onThisDisc) {
        return theDisc();
    }

    if (!found.cut && found.discs.length === 1) {
        findItOrSay(itIsOnAnotherDiscSays(name, found.discs, false), found.discs, again);
        return null;
    }

    restoring.what = { rows: found.rows, joins: found.joins, discs: found.discs, asked: false, name: name, then: again };
    restoreGo();

    return null;
}

// The whole chain of patches, in order, off one press. cmd sequences the
// installers and stops at the first that refuses; the dead gate is the
// same one every add-on obeys.
function runTheUpdate() {
    var game = gameAt(DISC.games, showing);
    var addOns = game ? (game.addOns || []) : [];
    var installed = isInstalled(game);

    // One at a time, as an add-on is: a second press while the patches run
    // quietly would start them a second time.
    if (!theUpdateCommand(addOns, installed, theDisc()) || anAddOnHasToWait()) {
        return;
    }

    // And not on a game that is running, as an add-on is not.
    if (anUpdateInstallsQuietly(theUpdateChain(addOns)) && aRunningGameIsLeftAlone(game, "Update")) {
        return;
    }

    var from = whereTheyRunFrom(theUpdateChain(addOns), whatTheUpdateButtonSays(addOns), runTheUpdate);

    if (from === null) {
        return;
    }

    // Patches the disc says are GOG's are run saying nothing, with the
    // game's bar: see "An update installed quietly".
    if (anUpdateInstallsQuietly(theUpdateChain(addOns))) {
        updateTheGameQuietly(game, theUpdateChain(addOns), from);
        return;
    }

    var line = theUpdateCommand(addOns, installed, from);

    // Run from the copy, they are several installers one after another and
    // nothing here hears the last of them close. The copy is not offered
    // for removal under them; it is again when this screen is next shown.
    if (from !== theDisc()) {
        withdrawTheCopysOffer();
    }

    var wrong = startTheCommand(line);

    if (wrong) {
        alert(wrong);
        return;
    }

    sayWhichFolderToChoose(game, whatInstallingTheUpdateIs(addOns));
}

