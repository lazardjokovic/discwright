function copyThisDisc() {
    var files = new ActiveXObject("Scripting.FileSystemObject");

    restoring.wanting = 0;
    restoring.stopped = false;
    restoring.stopping = false;
    aSetsDiscBeginsAsOne();

    theSetsCopy = {
        files: files,
        discRoot: theDisc(),
        dir: theRestoreFolder(),
        rows: theGathering().rows,
        discIn: SET.discIn,
        say: function (progress) {
            restoring.copying = progress.copying;
            restoring.done = progress.done;
            restoring.all = progress.all;
            restoring.startedAt = progress.startedAt || 0;
            restoring.rate = progress.rate || 0;
            restoring.read = progress.read;
            restoring.bytes = progress.bytes;

            if (restoring.copying && !restoring.ticking) {
                keepTheBarMoving();
            } else {
                sayTheSet();
            }
        },
        stop: function () {
            return !!restoring.stopping;
        },
        stopped: function () {
            theSetsCopy = null;
            restoring.stopping = false;
            restoring.stopped = true;
            restoring.stoppedOn = showing;
            restoring.copying = "";
            theSetStops();
            document.getElementById("stopTheCopy").className = "btn";
            showTheSet(gameAt(DISC.games, showing));
        },
        after: function (bad) {
            theSetsCopy = null;

            if (bad > 0) {
                aDiscWouldNotCopy(bad);
                return;
            }

            putThePiecesBack(files);
        }
    };

    copyTheSetDisc(theSetsCopy);
}

// Files of this disc would not copy. The drive is asked which disc is in it
// before the disc is blamed: one taken out while it was read was called
// scratched, and Install had to be pressed again. Seen on the test machine
// on 23 December 2026. It is asked for again instead, and the copy carries
// on by itself once it is back, as it does for the next disc.
function aDiscWouldNotCopy(bad) {
    seeWhichDiscIsIn(function (inTheDrive) {
        if (inTheDrive !== SET.discIn) {
            waitForTheNextDisc(scanTheSet());
            return;
        }

        theSetStops();
        showTheSet(gameAt(DISC.games, showing));
        sayWhatIsWrong(bad + " of the files on this disc would not copy.\n\nIt may be scratched. Press Install to try again, "
            + "or copy them in Explorer into " + theRestoreFolder() + ".");
    }, [SET.discIn]);
}

// Stop, while a disc of a set copies. Since 2.0.6, the owner's request: a
// copy could not be stopped once it began. The file it is in the middle of
// is taken away and everything before it stays, so Install carries on from
// there. Pressed twice, it is still one stop.
function stopTheCopy() {
    if (!theSetsCopy || restoring.stopping) {
        return;
    }

    restoring.stopping = true;
    document.getElementById("stopTheCopy").className = "btn dead";
    theStopButtonFollows();
}

// Puts back together every cut file whose pieces are all here, and goes on
// from what that leaves: installed from the folder when everything is in
// it, the next disc asked for when one is still to come, and stopped, with
// the button live again, when every disc is copied and a file would still
// not go back together. That last one used to leave the button dead for as
// long as the window stayed open.
function putThePiecesBack(files) {
    joinThePieces({
        files: files,
        dir: theRestoreFolder(),
        joins: theGathering().joins,
        say: function (progress) {
            restoring.joining = progress.joining;
            sayTheSet();
        },
        after: function (failed) {
            if (failed.length) {
                sayWhatIsWrong(failed.length + " file(s) could not be put back together:\n\n" + failed.join("\n")
                    + "\n\nThe pieces are still there, so nothing is lost. There may not be room.");
            }

            var scan = scanTheSet();
            showTheSet(gameAt(DISC.games, showing));

            if (scan.complete) {
                whenItIsAllHere();
            } else if (!scan.need.length) {
                theSetStops();
                showTheSet(gameAt(DISC.games, showing));
            } else {
                // Said for two seconds before the tray opens, with the
                // bar full: a disc that copied in moments went straight
                // to an open tray and read to the owner, on
                // 2026-11-10, as nothing having happened. Not a timer
                // that pretends to work, a pause that says it did.
                //
                // With the next disc here already, on the same stick or in
                // another drive, that is said, and no tray opens.
                var next = theDiscAtHand(scan.need);

                restoring.copied = next
                    ? theNextDiscIsHereSays(SET.discIn, restoring.all, next)
                    : discCopiedSays(SET.discIn, restoring.all, scan.need[0]);
                sayTheSet(scan);

                window.setTimeout(function () {
                    if (next) {
                        goOnToTheDiscAtHand(scan);
                        return;
                    }

                    restoring.copied = null;

                    // This disc is done with, so out it comes, and
                    // "put disc 2 in" arrives with the tray open.
                    ejectTheDisc(theDisc());
                    waitForTheNextDisc(scan);
                }, 2000);
            }
        }
    });
}

// The next disc is here, by the last look. Looked at once more, because a
// stick can be pulled out, and asked for like any other when it has been.
function goOnToTheDiscAtHand(scan) {
    seeWhichDiscIsIn(function (inTheDrive) {
        restoring.copied = null;

        if (!isOneOf(scan.need, inTheDrive)) {
            waitForTheNextDisc(scan);
            return;
        }

        theDiscInIs(inTheDrive);
        showTheSet(gameAt(DISC.games, showing));
        copyThisDisc();
    }, scan.need);
}

// This disc is done and the set is not. Ask for the next one, then watch the
// drive for it, which is what an installer did: you are told which disc, you
// put it in, and it carries on. Polled rather than told, because Windows
// has no event a page can hear for a disc arriving, and the poll is one
// small read of one line.
function waitForTheNextDisc(scan) {
    if (!scan.need.length) {
        theSetStops();
        showTheSet(gameAt(DISC.games, showing));
        return;
    }

    restoring.wanting = scan.need[0];

    // Drawn whole and not only the line, because Back comes alive for the
    // wait and that is drawn with the buttons.
    showTheSet(gameAt(DISC.games, showing));
    lookForTheDiscIn(1500);
}

// Never reads the disc itself: see lookAtTheDisc. A look is started, and
// asked after every half second until it is done, so the window stays free
// however long the drive takes to spin a new disc up.
function checkForTheNextDisc() {
    restoring.aLookIsDue = false;

    if (!restoring.wanting) {
        return;
    }

    if (restoring.looking && !jobIsDone(restoring.looking.job)) {
        lookForTheDiscIn(500);
        return;
    }

    var found = restoring.looking ? whatTheLookFound(restoring.looking) : null;
    restoring.looking = null;

    // A game whole on one disc is not copied anywhere, so there is no
    // folder to ask how far it has got: the disc it is on is all it wants.
    var scan = restoring.whole ? null : scanTheSet();

    if (scan && scan.complete) {
        restoring.wanting = 0;
        showTheSet(gameAt(DISC.games, showing));
        whenItIsAllHere();
        return;
    }

    if (found === null) {
        restoring.looking = lookAtTheDisc(theSetsHome());
        lookElsewhereToo();
        lookForTheDiscIn(500);
        return;
    }

    // Asked before where the disc is, never after: an answer that came between
    // the two was counted as given and not looked at, and the tray was opened
    // for a disc that was in another drive.
    var theyHaveAnswered = theOtherPlacesHaveHadTheirTime();
    var saidOfAnother = restoring.anotherSets;
    var inTheDrive = turnToTheDisc(whichDiscCameIn(found), scan ? scan.need : [restoring.wanting]);
    var wanted = restoring.whole && inTheDrive === restoring.wanting;

    for (var i = 0; scan && i < scan.need.length; i++) {
        if (scan.need[i] === inTheDrive) {
            wanted = true;
        }
    }

    if (wanted) {
        theDiscInIs(inTheDrive);
        restoring.wanting = 0;
        restoring.openTheTray = false;

        if (restoring.whole) {
            // Its disc is in. Now it is a game on the disc in the drive,
            // and the press that asked for the disc is carried out.
            theSetStops();
            showGame(showing);
            restoring.itsDiscCameIn = true;
            doTheThing();
            restoring.itsDiscCameIn = false;
            return;
        }

        showTheSet(gameAt(DISC.games, showing));
        copyThisDisc();
        return;
    }

    // Not the one, and it is still the disc that is in: the page says so
    // from here on, in its title and on its buttons. A disc of another set
    // is said on the line, and no longer once it is out again.
    if (theDiscInIs(inTheDrive) || saidOfAnother !== restoring.anotherSets) {
        showTheSet(gameAt(DISC.games, showing));
    }

    // Looked at, and not the one: out it comes, the once, so "put disc 3
    // in" arrives with the tray open. Not before the other places have been
    // looked in, where the wanted one may be.
    if (restoring.openTheTray && theyHaveAnswered) {
        restoring.openTheTray = false;
        ejectTheDisc(theDisc());
    }

    lookForTheDiscIn(1500);
}

