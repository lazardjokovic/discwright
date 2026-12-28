// Every file is in the folder: run the installer from there, and get out of
// the way. With nothing recorded to run, open the folder instead, which
// leaves them with the game and knowing where it is.
function installFromTheFolder() {
    var game = gameAt(DISC.games, showing);
    var dir = theRestoreFolder();
    var run = game && game.runs && String(game.runs).length > 0 ? onTheDisc(dir, game.runs) : "";
    var wrong;

    if (!run) {
        // A folder of game files, and nothing to install. The set is done
        // with, so the button comes back: it used to stay dead for as long
        // as the window was open. Then what the disc knows starts the game
        // is started, from the game's own folder inside the copy, or that
        // folder is opened for whoever knows which file it is.
        // Asked about on the page that asks where a game goes: it is
        // installed now, written down, and Play is the button's to offer.
        if (aSetsFolderIsInstalledNow(game, dir)) {
            return;
        }

        var folder = theGamesFolder(dir, game ? game.folder : "");
        var plays = whatToRunAfterCopying(game, folder);

        theSetStops();
        showTheSet(game);

        if (plays && !startIt(plays, folder)) {
            window.close();
            return;
        }

        wrong = openTheFolder(folder);

        if (wrong) {
            sayWhatIsWrong(wrong);
        }

        return;
    }

    // A game installed quietly is installed from here with the bar, and no
    // window of its installer's is opened.
    if (installASetsGameQuietly(game, run)) {
        return;
    }

    startTheInstaller(game, run, dir, dir);
}

// An installer that opens its own window, started and watched. saidFrom is
// the folder the line names, or nothing for one on the disc.
//
// Said first, and drawn, before the start that can hold the window: see
// startingTheInstallerSays in menu.js. The page still takes a press while
// Windows checks the file, so the button is dead from here on: a second
// press would start a second installer.
function startTheInstaller(game, run, from, saidFrom) {
    restoring.busy = true;
    holdBack();
    sayOnTheBigButton("Starting\u2026");
    document.getElementById("doIt").parentNode.className = "btn next dead";
    document.getElementById("restoreBar").style.display = "none";
    sayUnderneath(startingTheInstallerSays(saidFrom));

    window.setTimeout(function () {
        var wrong;

        anInstallerIsAboutToStart();
        wrong = startIt(run, from);

        if (wrong) {
            theSetStops();

            if (SET) {
                showTheSet(game);
            } else {
                sayOnTheBigButton(whatTheBigButtonSays(game));
                document.getElementById("doIt").parentNode.className = "btn next";
                sayUnderneath(null);
            }

            sayWhatIsWrong(wrong);
            return;
        }

        watchTheInstaller(game, run);
    }, 50);
}

// The menu stays while the installer runs, with the button grey and saying
// so, and says what the installer left when it closes: Play, if the game is
// on the machine now. Asked for by the owner on the first real set, where
// the menu vanished and the installer appeared a second later with nothing
// to say which was which.
function watchTheInstaller(game, run) {
    var exeName = String(run).split("/").join(BACKSLASH).split(BACKSLASH).pop();
    var seen = false;
    var polls = 0;
    var now;

    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    sayOnTheBigButton("Installing\u2026");
    document.getElementById("doIt").parentNode.className = "btn next dead";
    document.getElementById("restoreBar").style.display = "none";
    sayUnderneath(whatInstallingSays(game.name));

    function look() {
        var running = installerIsRunning(exeName);
        var installed, wentTo;

        polls++;

        if (running) {
            seen = true;
        }

        if (!whenTheInstallerIsDone(seen, running, polls)) {
            window.setTimeout(look, 2000);
            return;
        }

        restoring.busy = false;
        restoring.installing = false;
        wentTo = findWhereItWent(game);
        installed = isInstalled(game);
        now = gameAt(DISC.games, showing);

        if (SET) {
            showTheSet(game);
        } else {
            sayOnTheBigButton(whatTheBigButtonSays(now));
            document.getElementById("doIt").parentNode.className = "btn next";
        }

        // Somebody went to another game while this one installed: the buttons
        // on screen are that game's, and only the line is about this one.
        if (now !== game) {
            showAddOnsOf(now);
            sayUnderneath(wentTo || whatTheInstallerLeft(installed, game.name, 0, ""));
            fitTheAddOns();

            if (!installed) {
                goOnLookingForIt(game);
            }

            return;
        }

        // On a set as on any disc: the add-ons were drawn dead before the
        // game was installed, and on a set they stayed drawn that way
        // after it, under a line saying to install the game first.
        showAddOnsOf(game);

        offerToRemoveTheCopy(installed);

        // Where another shop's installer put it, which nobody else knows;
        // but not over the line about a copy that may go.
        if (wentTo && document.getElementById("removeTheCopy").style.display !== "block") {
            sayUnderneath(wentTo);
            fitTheAddOns();
        }

        if (!installed) {
            goOnLookingForIt(game);
        }
    }

    window.setTimeout(look, 2000);
}

// After the installer: the line about what it left, and on a set with the
// game installed, the button that removes the copy the discs were put back
// into. The copy was the means; the installed game is the end. Offered and
// never done by itself, which is the owner's design.
function offerToRemoveTheCopy(installed) {
    var game = gameAt(DISC.games, showing);
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var dir = SET ? theShare().dir : "";
    var bytes = SET && installed && theCopyMayGo(game, dir) ? bytesIn(files, dir) : 0;
    var button = document.getElementById("removeTheCopy");

    sayUnderneath(whatTheInstallerLeft(installed, game.name, bytes, dir));

    button.innerText = bytes > 0 ? removeTheCopyButtonSays(bytes) : "";
    button.style.display = bytes > 0 ? "block" : "none";
    fitTheAddOns();
}

// The copy of the game on screen, offered for removal whenever the game is
// installed and the copy is still there, and not only in the moment after
// its installer closed.
//
// That moment was the one chance. Going back to the list and returning lost
// the button on a set several games share, an add-on fetched off the discs
// by itself left its gigabytes with nothing to offer them back, and a menu
// opened again another day said Play over a copy nobody would think to look
// for. Never while the set is at work, never for a game that is not
// installed, which still needs its copy to install from, and never on a
// preview. A folder of game files is not installed in this sense at all:
// its copy is the game, and it is never offered.
function offerTheCopyThatIsThere(game) {
    var button = document.getElementById("removeTheCopy");
    var bytes = 0;
    var dir;

    // Nor while an add-on installs: it may be running from that copy.
    if (!SET || restoring.busy || addOnRunning !== null || whyNothingRuns()
            || whereItIs() !== "gathered" || !isInstalled(game)) {
        return;
    }

    try {
        dir = theRestoreFolder();
        bytes = theCopyMayGo(game, dir) ? bytesIn(new ActiveXObject("Scripting.FileSystemObject"), dir) : 0;
    } catch (cannotLook) {
        bytes = 0;
    }

    if (bytes > 0) {
        button.innerText = removeTheCopyButtonSays(bytes);
        button.style.display = "block";
        fitTheAddOns();
    }
}

// See theCopyOfAGameMayGo in menu.js.
function theCopyMayGo(game, dir) {
    return !!game && theCopyOfAGameMayGo(dir, game, whereTheGameIs(game.match || game.name));
}

function removeTheCopyNow() {
    var game = gameAt(DISC.games, showing);
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var dir = SET ? theShare().dir : "";
    var wrong;

    // Asked again at the press: this deletes a folder.
    if (!theCopyMayGo(game, dir)) {
        document.getElementById("removeTheCopy").style.display = "none";
        return;
    }

    wrong = removeTheCopy(files, dir);

    if (wrong) {
        sayWhatIsWrong(wrong);
        return;
    }

    document.getElementById("removeTheCopy").style.display = "none";
    sayUnderneath("The copy is gone. " + whatTheInstallerLeft(true, game.name));
}

