// ----------------------------------------------------------- the engine

// Makes a folder and every folder above it.
function makeTheWholePath(files, path) {
    var parent = files.GetParentFolderName(path);

    if (parent && parent.length > 0 && !files.FolderExists(parent)) {
        makeTheWholePath(files, parent);
    }

    if (!files.FolderExists(path)) {
        files.CreateFolder(path);
    }
}

// The size of a file under a folder, or -1 when it is not there, which is
// what setScan asks.
function sizeOfUnder(files, dir) {
    return function (relativePath) {
        try {
            var path = onTheDisc(dir, relativePath);

            return files.FileExists(path) ? files.GetFile(path).Size : -1;
        } catch (cannotTell) {
            return -1;
        }
    };
}

// Takes the read-only off a file that has just been copied.
//
// A file on a CD is read-only, and every way of copying one carries the
// attribute across: robocopy does, and so does FileSystemObject.CopyFile.
//
// WHICH DEFEATS THE WHOLE POINT OF COPYING IT. The comment above
// whatToDoWith says why that button exists: a game run off a disc cannot
// save, because the disc is read-only and the first thing it writes either
// fails or goes nowhere. The copy was read-only too, so a game copied onto
// the machine so that it could save still could not save over anything that
// came off the disc. Three comments in this file knew that files off a CD
// arrive read-only and none of them did anything about it.
//
// Not fatal when it fails: a game that cannot save is worse than a game
// whose attribute would not change, and the copy is there either way.
function makeItWritable(files, path) {
    try {
        var file = files.GetFile(path);

        // Bit 1 is read-only, and it is cleared rather than the whole set
        // being replaced, because hidden and system belong to whoever made
        // the file and are none of this menu's business.
        if (file.Attributes & 1) {
            file.Attributes = file.Attributes - 1;
        }

        return null;
    } catch (wrong) {
        return String(path);
    }
}

// Makes the folder a game was copied into one that can be seen.
//
// Windows marks the top folder of every stick and hard drive hidden and
// system, and robocopy puts the marks of the folder it copies from on the
// one it copies into, whatever it is told about folders. So a game of files
// installed off a stick was in a folder Explorer does not show, and Windows
// would not rename it either, so Uninstall said the game was in use. Found
// on a real stick on 1 January 2027. A disc's top folder is not marked.
//
// Only the game's own folder is asked about. What is hidden inside it was
// hidden by whoever made the game.
function letTheFolderBeSeen(files, dir) {
    try {
        var folder = files.GetFolder(dir);

        // Bit 2 is hidden and bit 4 is system, which are refused together
        // with the one that says it is a folder.
        if (folder.Attributes & 6) {
            folder.Attributes = folder.Attributes & 33;
        }
    } catch (notThere) {
    }
}

// Copies a game off a disc onto the machine, one file at a time, WITHOUT
// holding on to the thread while each one goes.
//
// WHY A JOB AND NOT CopyFile. FileSystemObject.CopyFile does not return
// until the file is there, and a script that has not returned cannot repaint
// its own window. A game that is one large file therefore froze the bar at
// whatever the file before it had reached, and Windows painted the menu with
// the not-responding ghost: the hung-program treatment, on the one screen
// whose entire job is to say that something is happening. Watched on a real
// disc on 2026-11-05, 126 MB in one file, case 7.
//
// The comment this replaces said one file per tick was enough to keep the
// window alive. It is not, and the set restore has known so for longer:
// "a bar that only moves when a file finishes is a bar that never moves on a"
// "disc with one file on it". This is the same machinery that fixed it there,
// finally brought across, so the program has one way of copying rather than
// a good one and a bad one.
//
// work is {files, items, from, destination, say, after}. items is what
// whatThereIsToCopy gathered, from is the folder on the disc they came out
// of, say is called with {copying, done, all, startedAt, rate} as it goes,
// and after with how many files would not copy and how many would not be
// made writable. over is whether a file that is there already is
// replaced outright, which a patch needs and a game does not.
//
// Robocopy leaves a file alone when the one that is there has its size and
// date, and a patch is often a byte changed out of an archive that dates
// everything alike. Told to copy the same ones too, it still left one time in
// three what it calls modified, and the switch for those is not in every
// Windows. Found by this menu's own tests, 25 December 2026.
//
// How often a file that is held is tried again, over a whole patch, 400
// milliseconds apart. What a patch has just written is read by whatever looks
// at new files, and the next patch may want to replace it that moment: given
// up on at once, the game was left half updated for nothing. Over the patch
// and not for each file, or a game with a hundred of them held would take
// minutes to say so.
var TRIES_AT_WHAT_IS_HELD = 20;

function copyAGameOff(work) {
    var sizeOf = sizeOfUnder(work.files, work.destination);
    var state = { at: 0, bad: 0, stuck: 0, done: 0, all: howMuchInAll(work.items), startedAt: 0, samples: [], unsettled: [], moreTries: TRIES_AT_WHAT_IS_HELD };

    // Does what a held file may stop, again after a moment for as long as
    // there are tries left, and then says whether it went.
    function whenItGoes(attempt, then) {
        if (attempt()) {
            then(true);
        } else if (state.moreTries <= 0) {
            then(false);
        } else {
            state.moreTries--;
            window.setTimeout(function () { whenItGoes(attempt, then); }, 400);
        }
    }

    // The old ones that were held when they should have gone, or come back.
    function settleTheRest() {
        var one = state.unsettled.shift();

        if (!one) {
            work.say({ copying: "", done: state.done, all: state.all });
            work.after(state.bad, state.stuck);
            return;
        }

        whenItGoes(function () { return settleTheOldOne(work.files, one.path, one.arrived); }, settleTheRest);
    }

    function next() {
        var one, relative, landing;

        if (state.at >= work.items.length) {
            settleTheRest();
            return;
        }

        one = work.items[state.at];

        // The list carries Windows separators because it is read back off a
        // disk; everything that builds a path here speaks in forward slashes.
        relative = String(one.to).split(BACKSLASH).join("/");
        landing = onTheDisc(work.destination, relative);

        state.startedAt = (new Date()).getTime();

        var saying = {
            copying: (state.at + 1) + " of " + work.items.length,
            done: state.done,
            all: state.all,
            startedAt: state.startedAt,
            rate: rateFrom(state.samples, startingRateFor(state.all))
        };

        work.say(saying);

        try {
            makeTheWholePath(work.files, work.files.GetParentFolderName(landing));
        } catch (cannotMake) {
        }

        if (!work.over) {
            copyIt(one, relative, landing, saying);
            return;
        }

        // One that cannot be moved is in use, and would have been left as it was.
        whenItGoes(function () { return setTheOldOneAside(work.files, landing); }, function (itWent) {
            if (itWent) {
                copyIt(one, relative, landing, saying);
                return;
            }

            state.bad++;
            state.at++;
            next();
        });
    }

    function copyIt(one, relative, landing, saying) {
        var job = startAJob(setCopyCommand(work.from, work.destination, relative));

        waitForJob(job, function (code) {
            // Both questions, as the set copy asks them: robocopy says 8 and
            // up for a failure and the size says whether the bytes are there,
            // and neither answer is enough on its own.
            var arrived = code < 8 && sizeOf(relative) === one.bytes;

            letTheFolderBeSeen(work.files, work.destination);

            if (work.over && !settleTheOldOne(work.files, landing, arrived)) {
                state.unsettled.push({ path: landing, arrived: arrived });
            }

            if (!arrived) {
                state.bad++;
            } else {
                state.done += one.bytes;
                state.samples.push({ bytes: one.bytes, seconds: ((new Date()).getTime() - state.startedAt) / 1000 });

                if (makeItWritable(work.files, landing)) {
                    state.stuck++;
                }
            }

            state.at++;
            next();
        }, howMuchHasBeenRead(job, saying, one.bytes, work.say));
    }

    next();
}

// Where a file about to be replaced waits until the new one is there.
function theOldOneOf(path) {
    return path + ".before-the-patch";
}

// Moves a file about to be replaced out of the way, and answers whether
// none is left where the new one goes.
//
// Moved and not deleted: with the disc pulled out part way, a deleted one
// left a game with nothing to start it.
function setTheOldOneAside(files, path) {
    try {
        if (files.FileExists(path)) {
            if (files.FileExists(theOldOneOf(path))) {
                files.DeleteFile(theOldOneOf(path), true);
            }

            files.MoveFile(path, theOldOneOf(path));
        }

        return true;
    } catch (inUse) {
        return false;
    }
}

// The old one goes once the new one is there, and comes back when it is not.
// Answers whether it did, or there was none.
function settleTheOldOne(files, path, arrived) {
    try {
        if (!files.FileExists(theOldOneOf(path))) {
            return true;
        }

        if (arrived) {
            files.DeleteFile(theOldOneOf(path), true);
            return true;
        }

        if (files.FileExists(path)) {
            files.DeleteFile(path, true);
        }

        files.MoveFile(theOldOneOf(path), path);
        return true;
    } catch (held) {
        // Left beside it for now: a file too many is better than one missing.
        return false;
    }
}

// Copies one disc's share of the set into the folder, one file at a time,
// each started and then waited for.
//
// work is {files, discRoot, dir, rows, discIn, say, after}. say is called
// with {copying: "3 of 9", done: bytes, all: bytes} as it goes, and after
// with how many files would not copy. Both questions are asked of every
// file, because neither answer is enough on its own: robocopy says 8 and up
// for a real failure, and a disc that goes unreadable part way leaves a
// short file that robocopy pre-sized to its full length.
function copyTheSetDisc(work) {
    var mine = setRowsOf(work.rows, work.discIn);
    var sizeOf = sizeOfUnder(work.files, work.dir);
    var state = { at: 0, bad: 0, done: 0, all: 0, startedAt: 0, samples: [] };
    var i;

    for (i = 0; i < mine.length; i++) {
        state.all += mine[i].bytes;
    }

    // Somebody pressed Stop just as a file ended, when nothing was running to
    // be stopped. It was lost then: the button stayed at "Pausing" and the
    // next disc was copied.
    function stoppedBetweenFiles() {
        if (!(work.stop && work.stop())) {
            return false;
        }

        work.say({ copying: "", done: state.done, all: state.all });

        if (work.stopped) {
            work.stopped();
        }

        return true;
    }

    function next() {
        var row;

        if (stoppedBetweenFiles()) {
            return;
        }

        if (state.at >= mine.length) {
            work.say({ copying: "", done: state.done, all: state.all });
            work.after(state.bad);
            return;
        }

        row = mine[state.at];

        // Already here and the right size, from an earlier go at this disc.
        if (sizeOf(row.path) === row.bytes) {
            state.done += row.bytes;
            state.at++;
            next();
            return;
        }

        state.startedAt = (new Date()).getTime();

        var saying = {
            copying: (state.at + 1) + " of " + mine.length,
            done: state.done,
            all: state.all,
            startedAt: state.startedAt,
            rate: rateFrom(state.samples, startingRateFor(state.all))
        };

        work.say(saying);

        try {
            makeTheWholePath(work.files, work.files.GetParentFolderName(onTheDisc(work.dir, row.path)));
        } catch (cannotMake) {
        }

        var job = startAJob(setCopyCommand(work.discRoot, work.dir, row.path));
        var watching = howMuchHasBeenRead(job, saying, row.bytes, work.say);

        // What is copying now, for a stop to end: see theCopyEnds.
        work.running = { job: job, path: onTheDisc(work.dir, row.path) };

        waitForJob(job, function (code) {
            work.running = null;
            letTheFolderBeSeen(work.files, work.dir);

            if (code >= 8 || sizeOf(row.path) !== row.bytes) {
                state.bad++;
            } else {
                state.done += row.bytes;
                state.samples.push({ bytes: row.bytes, seconds: ((new Date()).getTime() - state.startedAt) / 1000 });

                // The read-only it came off the disc with, taken off, as a
                // game copied off one disc has had since case 7. A folder of
                // game files that came on a set was put back together
                // read-only, so the game it made could not save over
                // anything it shipped with. Nothing is said when it will not
                // go: an installer does not care, and the copy is there.
                makeItWritable(work.files, onTheDisc(work.dir, row.path));
            }

            state.at++;
            next();
        }, function () {
            // Somebody pressed Stop: the copy ends here, the file it was in
            // the middle of goes, and what was copied before it stays.
            if (work.stop && work.stop()) {
                theCopyEnds(work);
                work.say({ copying: "", done: state.done, all: state.all });

                if (work.stopped) {
                    work.stopped();
                }

                return false;
            }

            watching();
            return true;
        });
    }

    next();
}

// Ends the file a set is copying, if one is, and takes away what it left.
//
// Since 2.0.6, the owner's request: a set's copy could not be stopped once
// it began, and closing the menu left robocopy running out of sight. Two
// things have to happen. The job ends: the command around robocopy first,
// so it cannot go on to say robocopy finished, then robocopy. And the file
// goes: robocopy sizes a file to its full length before it writes it, so
// half a file left behind is the right size, and the next Install would
// take it as copied and install from it. Everything copied before it stays,
// and the next Install carries on from there.
function theCopyEnds(work) {
    var running = work && work.running;

    if (!running) {
        return false;
    }

    work.running = null;
    stopAJob(running.job);
    letTheFolderBeSeen(work.files, work.dir);

    // The file is let go of when robocopy's process has gone, a moment after
    // it is told to. Tried for two seconds.
    var until = (new Date()).getTime() + 2000;

    do {
        try {
            if (!work.files.FileExists(running.path)) {
                return true;
            }

            work.files.DeleteFile(running.path, true);
            return true;
        } catch (stillHeld) {
            waitAMoment(100);
        }
    } while ((new Date()).getTime() < until);

    return false;
}

// A menu with no frame, put out of the way: what minimising is for it.
//
// Since 2.0.6, the owner's request. Windows gives a window with no frame no
// minimise of its own, and the page has no way to ask for one: measured, a
// frameless HTA has no system menu and no minimise box, and Alt+Space does
// nothing. So the window moves off the screen, where Windows itself keeps a
// minimised window, and the desktop is made the window in front, so the
// menu's button on the taskbar is a button to press. Pressing it, or Alt+Tab
// to it, makes it the window in front again, and bringBack puts it where it
// was. Nothing outside the page is started, so nothing can be refused.
function tuckAway(win, shell) {
    win.tuckedAt = { left: win.screenLeft, top: win.screenTop };
    win.moveTo(-32000, -32000);

    try {
        shell.AppActivate("Program Manager");
    } catch (noDesktop) {
        // Out of sight and still in front: pressing the taskbar button then
        // minimises it the ordinary way, and pressing it again brings it
        // back, which is when bringBack puts it where it was.
    }
}

// Where a menu put out of the way was, put back when it is the window in
// front again. Nothing when it was not put away.
function bringBack(win) {
    if (!win.tuckedAt) {
        return false;
    }

    win.moveTo(win.tuckedAt.left, win.tuckedAt.top);
    win.tuckedAt = null;
    return true;
}

// Ends a job started with startAJob: the command it runs in, and whatever
// that command started. The command first, so that when its program ends it
// does not go on to write the flag that says the job finished. Nothing when
// nothing is found, as a job that had just finished.
function stopAJob(job) {
    var ended = 0;

    try {
        var wmi = wmiFor("cimv2");
        var name = String(job.flag).split(BACKSLASH).join("/").split("/").pop();
        var commands = new Enumerator(wmi.ExecQuery(
            "SELECT * FROM Win32_Process WHERE Name = 'cmd.exe' AND CommandLine LIKE '%" + name + "%'"));

        for (; !commands.atEnd(); commands.moveNext()) {
            var command = commands.item();

            try { command.Terminate(); ended++; } catch (goneAlready) { }

            // What it started is looked for once it has gone, not before: a
            // Stop pressed as a copy begins found the command before its
            // robocopy was listed, and the robocopy it had just asked for
            // went on alone and wrote the file the stop takes away. A child
            // keeps its parent's id after the parent has gone, and a command
            // that has gone starts nothing more.
            var children = new Enumerator(wmi.ExecQuery(
                "SELECT * FROM Win32_Process WHERE ParentProcessId = " + command.ProcessId));

            for (; !children.atEnd(); children.moveNext()) {
                try { children.item().Terminate(); ended++; } catch (goneToo) { }
            }
        }
    } catch (cannotAsk) {
    }

    return ended;
}

// Waits without a window to wait in: a short busy pause, for the moment a
// stopped process takes to let go of its file. Under the menu's engine there
// is no Sleep, and under cscript there is.
function waitAMoment(ms) {
    // Called and not looked at: the script host's own methods cannot be
    // read as properties, and asking whether WScript.Sleep is there throws.
    if (typeof WScript !== "undefined") {
        try {
            WScript.Sleep(ms);
            return;
        } catch (noSleep) {
        }
    }

    var until = (new Date()).getTime() + ms;

    while ((new Date()).getTime() < until) {
    }
}

// What a copy does while one file works: about once a second, it asks how
// much robocopy has read and, when that can be told, says the same progress
// again with read and the file's size in it, so the bar is drawn from the
// bytes rather than the clock. Every other look, because a look comes every
// 400 ms and a WMI question is not free.
function howMuchHasBeenRead(job, saying, bytes, say) {
    var looks = 0;

    return function () {
        looks++;

        if (looks % 2 !== 0) {
            return;
        }

        var read = bytesReadSoFar(job, "robocopy.exe");

        if (read >= 0) {
            say({
                copying: saying.copying,
                done: saying.done,
                all: saying.all,
                startedAt: saying.startedAt,
                rate: saying.rate,
                read: read,
                bytes: bytes
            });
        }
    };
}

// Puts every cut file back together whose pieces are all here, one at a
// time, and deletes the pieces only once the finished file is the right
// size, because a join that half worked and then removed its own evidence is
// the one failure here that cannot be recovered from.
//
// The delete is forced, because a file copied off a CD arrives read-only,
// robocopy carries the attribute over, and DeleteFile without the force flag
// refuses a read-only file. On the first real set the join was perfect and
// both pieces stayed behind, 1.2 GB of them.
//
// work is {files, dir, joins, say, after}. after is called with the names of
// the files that could not be put back together.
function joinThePieces(work) {
    var sizeOf = sizeOfUnder(work.files, work.dir);
    var todo = [];
    var failed = [];
    var i, k, all, join;

    for (i = 0; i < work.joins.length; i++) {
        join = work.joins[i];

        if (sizeOf(join.path) === join.bytes) {
            continue;
        }

        all = true;

        for (k = 0; k < join.pieces.length; k++) {
            if (sizeOf(join.pieces[k]) < 0) {
                all = false;
                break;
            }
        }

        if (all) {
            todo.push(join);
        }
    }

    function next(at) {
        var piece;

        if (at >= todo.length) {
            work.say({ joining: "" });
            work.after(failed);
            return;
        }

        work.say({ joining: todo[at].path });

        waitForJob(startAJob(setJoinCommand(work.dir, todo[at])), function () {
            if (sizeOf(todo[at].path) === todo[at].bytes) {
                for (piece = 0; piece < todo[at].pieces.length; piece++) {
                    try { work.files.DeleteFile(onTheDisc(work.dir, todo[at].pieces[piece]), true); } catch (stillOpen) { }
                }
            } else {
                failed.push(todo[at].path);
            }

            next(at + 1);
        });
    }

    next(0);
}

