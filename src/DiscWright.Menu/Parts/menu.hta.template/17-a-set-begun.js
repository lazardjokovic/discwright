// Pressing Install on a disc of a set: the whole job, from this disc to the
// installer, with nothing asked on the way unless something is wrong.
function restoreGo() {
    restoring.stopped = false;
    var preview = whyNothingRuns();

    if (preview) {
        sayWhatIsWrong(preview);
        return;
    }

    var files = new ActiveXObject("Scripting.FileSystemObject");

    var mine = theGathering();

    // Where it goes, asked on its own page on the first press in this window
    // and not on the discs after it. The wording is installPageSays in
    // menu.js; the page shows it, and Copy and install comes back here.
    if (!mine.asked) {
        showWhere();
        return;
    }

    var dir = theRestoreFolder();

    try {
        makeTheWholePath(files, dir);
    } catch (cannotMake) {
        // The page asks again at the next press, where another folder can be
        // picked. Kept as answered, every press after this one said the same
        // and nothing but closing the menu got past it.
        theSetStops();
        mine.asked = false;
        sayWhatIsWrong("That folder could not be made: " + dir);
        return;
    }

    var scan = scanTheSet();

    if (!scan.total) {
        theSetStops();
        sayWhatIsWrong(restoreSentence(scan, SET.discIn, null, dir));
        return;
    }

    if (scan.complete) {
        whenItIsAllHere();
        return;
    }

    // Room for the whole of it, asked once at the start rather than found
    // out at ninety per cent on the last disc.
    try {
        var drive = files.GetDrive(files.GetDriveName(dir));
        var need = setBytesNeeded(mine.rows, mine.joins) - scan.bytes * (scan.ok / Math.max(1, scan.total));

        if (drive.FreeSpace < need) {
            theSetStops();
            mine.asked = false;
            sayWhatIsWrong("There is not enough room to install this game.\n\nIt needs about "
                + Math.round(need / 1048576) + " MB free in " + dir + " while it works, and the drive has "
                + Math.round(drive.FreeSpace / 1048576) + " MB.");
            return;
        }
    } catch (cannotTell) {
    }

    restoring.busy = true;
    showTheSet(gameAt(DISC.games, showing));

    // Every file is here and one that was cut is still in pieces: an
    // earlier go could not put it back together, for want of room as a
    // rule. No disc is wanted, so it is tried again.
    if (!scan.need.length) {
        putThePiecesBack(files);
        return;
    }

    // The drive is asked which disc is in it before anything is copied
    // off it. The page stays open while discs are swapped, by hand as well
    // as when it asks, and copying what it believed was in copied disc 2's
    // files off disc 3: every one of them "would not copy", and the disc
    // was called scratched.
    seeWhichDiscIsIn(function (inTheDrive) {
        theDiscInIs(inTheDrive);

        var now = scanTheSet();

        showTheSet(gameAt(DISC.games, showing));

        // Nothing in the drive that is wanted: no disc of the set at all,
        // one whose share is copied already, or, on a set several games
        // share, one with none of this game on it. Another is asked for,
        // and unless this one was simply done with, the tray is opened.
        if (inTheDrive === 0 || now.mineTotal === 0 || now.mineHere >= now.mineTotal) {
            restoring.openTheTray = inTheDrive === 0 || now.mineTotal === 0;
            waitForTheNextDisc(now);
            return;
        }

        copyThisDisc();
    }, scan.need);
}

// Every file of what was being copied is in the folder. For a game, its
// installer is run from there. For an add-on fetched by itself, whoever
// asked for it is told, and runs it.
function whenItIsAllHere() {
    var then = restoring.what ? restoring.what.then : null;

    if (!then) {
        installFromTheFolder();
        return;
    }

    theSetStops();
    showGame(showing);

    // Whoever asked for it runs it, and takes the copy's offer away while
    // it runs: see withdrawTheCopysOffer.
    then();
}

// The button that removes the copy, taken away while something is run from
// that copy: an add-on's installer, or the updates one after another.
function withdrawTheCopysOffer() {
    if (SET) {
        document.getElementById("removeTheCopy").style.display = "none";
        fitTheAddOns();
    }
}

