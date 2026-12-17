// The one big button.
//
// The starting itself is in menu.js, where cscript can run it against a real
// executable. An HTA is invisible to UI Automation, so nothing can press a
// button in this page: whatever lives here can never be tested.
function doTheThing() {
    var game = gameAt(DISC.games, showing);
    var where = whereTheGameIs(game ? (game.match || game.name) : "");
    var doing = whatPressingItDoes(game, where, theDisc());
    var wrong;

    // A disc of a set cannot install on its own. The game is put back
    // together from every disc first, and installed from there. Unless it
    // is already on the machine, in which case the button says Play and
    // does that.
    // Already at it. The button is drawn dead while a set copies, joins or
    // waits for the next disc, and a press on it does nothing rather than
    // starting a second copy over the first.
    //
    // On any disc, not only a set's: with one game installing, Back and then
    // another game's grey Install started a second installer on top of it.
    if (restoring.busy) {
        return;
    }

    // Nor while the disc is being checked: two readers on one disc slow
    // each other down and either can be the one that reads it wrong.
    if (checking) {
        return;
    }

    if (SET && !where) {
        // Where its share of the set is decides it. Spread over discs, it
        // is copied off them first. Whole on another disc, that disc is
        // asked for. Whole on this one, it is a game on a disc, and the
        // rest of this is what a disc that stands alone does.
        var sits = whereItIs();

        if (sits === "gathered") {
            restoreGo();
            return;
        }

        if (sits === "elsewhere") {
            askForItsDisc();
            return;
        }

        // Here, as far as this page knows, and what it knows may be a disc
        // ago: the menu stays open while discs are swapped by hand. Asked
        // of the drive, then, and when the game is not on what is in it,
        // its disc is asked for like any other. Not asked again once that
        // disc has come in: a file that is missing from its own disc is
        // said to be missing, and not waited for for ever.
        if (sits === "here" && !restoring.itsDiscCameIn && !itIsOnTheDiscInTheDrive(game)) {
            askForItsDisc();
            return;
        }
    }

    if (!doing) {
        alert("There is nothing on this disc for that button to start.");
        return;
    }

    if (doing.act === "copy") {
        copyItAndPlayIt(game, doing.run);
        return;
    }

    // An installer the disc says is GOG's is run saying nothing, and the
    // page asks where the game goes first, since nothing else will.
    if (doing.act === "install" && installsQuietly(game)) {
        askWhereAGameGoes(game, doing.run);
        return;
    }

    wrong = startIt(doing.run, doing.from, doing.args);

    if (wrong) {
        alert(wrong);
        return;
    }

    // An installer is watched, and the menu stays to say what it left.
    // Playing hands over to the game, and the menu has no further part in
    // it: it gets out of the way rather than sitting on top of what started.
    if (doing.act === "install") {
        watchTheInstaller(game, doing.run);
        return;
    }

    window.close();
}

// Copying a game off the disc onto the machine.
//
// WHAT IS LEFT HERE IS THE PAGE. Asking where it should go, drawing the
// bar, and deciding what to do once it has arrived. The copying is
// copyAGameOff in menu.js, which is run by the suite under cscript, because
// 21 of the 35 functions that used to live in this file were named by no
// test at all and the whole of this flow was among them. Both bugs case 7
// found by hand were in code the suite could have caught.
var copying = null;

function copyItAndPlayIt(game, fromFolder) {
    var files, chosen, destination, items;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
    } catch (noFiles) {
        alert("This machine will not let the menu copy anything.");
        return;
    }

    chosen = askWhereToPutIt(game);

    if (!chosen) {
        return;
    }

    destination = chosen;
    items = whatThereIsToCopy(files, fromFolder, DISC.oursNotTheGame);

    if (items.length === 0) {
        alert("There is nothing in that folder to copy.");
        return;
    }

    try {
        if (!files.FolderExists(destination)) {
            makeTheWholePath(files, destination);
        }
    } catch (cannotMake) {
        alert("That folder could not be made: " + destination);
        return;
    }

    copying = { done: 0, all: howMuchInAll(items), copying: "", startedAt: 0, rate: 0, ticking: false };

    copyAGameOff({
        files: files,
        items: items,
        from: fromFolder,
        destination: destination,
        say: function (progress) {
            copying.copying = progress.copying;
            copying.done = progress.done;
            copying.all = progress.all;
            copying.startedAt = progress.startedAt || 0;
            copying.rate = progress.rate || 0;
            copying.read = progress.read;
            copying.bytes = progress.bytes;

            if (copying.copying && !copying.ticking) {
                keepTheGameBarMoving();
            } else {
                sayHowFarAlong();
            }
        },
        after: function (bad, stuck) {
            finishTheCopy(files, items, destination, game, bad, stuck);
        }
    });
}

// Where to put it. Offered, not decided: somebody with a small system disc and
// a big one for games knows better than this menu does.
function askWhereToPutIt(game) {
    var home, suggested, picked;

    try {
        home = new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%USERPROFILE%");
    } catch (noShell) {
        home = "";
    }

    suggested = whereToCopyTo(home, game ? game.name : "Game");

    try {
        picked = new ActiveXObject("Shell.Application")
            .BrowseForFolder(0, "Where should " + (game ? game.name : "it") + " go?", 0);

        if (!picked) {
            return null;
        }

        // Tidied the way the suggestion is, or a game with a colon in its
        // name, which is most of the ones with a subtitle, cannot be copied.
        return onTheDisc(picked.Self.Path, folderNameFor(game ? game.name : "Game"));
    } catch (noBrowser) {
        // No folder picker is not a reason to refuse. The suggestion is a
        // perfectly good answer and the person is told where it went.
        return suggested;
    }
}

// Redraws the bar twice a second while a file copies, because nothing else
// happens between the start of a file and its end, and a bar that only moves
// when a file finishes is a bar that never moves on a disc with one file on
// it. The set restore has had this since the first real set; the copy off a
// single disc went without it until a 126 MB file made Windows call the menu
// not responding.
function keepTheGameBarMoving() {
    if (!copying || !copying.copying) {
        if (copying) {
            copying.ticking = false;
        }

        return;
    }

    copying.ticking = true;
    sayHowFarAlong();
    window.setTimeout(keepTheGameBarMoving, 500);
}

function sayHowFarAlong() {
    if (!copying) {
        return;
    }

    sayUnderneath(restoreBarPercent(copying, (new Date()).getTime()) + "% copied");
}

function finishTheCopy(files, items, where, game, bad, stuck) {
    var next = whatToDoAfterACopy(game, where, bad, stuck, everythingArrived(files, items, where));

    copying = null;
    sayUnderneath(null);

    if (next.act === "stop") {
        alert(next.say);
        return;
    }

    if (next.say) {
        alert(next.say);
    }

    // Playing hands over to the game, and the menu has no further part in it.
    if (next.act === "run" && !startIt(next.what, where)) {
        window.close();
        return;
    }

    // Nothing to run, or it would not run. Either way they have the game and
    // should be shown where it is rather than left guessing.
    if (openTheFolder(where)) {
        alert("It is copied, and it is in " + where + ".");
    }
}
// Whether a set's copy, its join or its wait for the next disc is under
// way, rather than the installer: the time the disc must be left alone.
function aCopyIsReadingTheDisc() {
    return !!(SET && restoring.busy && !restoring.installing);
}

