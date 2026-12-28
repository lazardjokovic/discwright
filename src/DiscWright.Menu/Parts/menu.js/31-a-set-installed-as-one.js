
// ===========================================================================
// A game on several discs, installed as one thing.
//
// The owner, on 18 December 2026, after seeing a set installed: the button
// said "Install disc 1 of 2", the bar filled and emptied once for every disc
// and once more for the installer, and the line talked of copying files. His
// rule: a game on several discs says "Install", and there is ONE bar for all
// of it, the discs being copied and then the installing, which only the last
// disc sets going. And the copy the installer was put together in is removed
// by itself once the game is installed, since it was only ever the means.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// How much of the one bar the copying off the discs is, out of a hundred,
// for a game that has an installer to run afterwards. Reading the discs is
// the slow part: a CD gives a megabyte or so a second, and the installer
// then reads the same bytes back off the hard drive many times faster.
var A_SETS_COPYING_IS = 60;

// How far a set is, out of a hundred, never 100 and never behind was.
//
// copied of all is what has come off the discs in bytes. installing says
// the installer is running, and installPercent is how far that is, below
// zero when nobody can tell. A folder of game files has no installer, and
// its copying is the whole of the bar.
function howFarASetIs(copied, all, installing, installPercent, hasAnInstaller, was) {
    var copying = hasAnInstaller ? A_SETS_COPYING_IS : 100;
    var far;

    if (installing) {
        far = copying + (installPercent > 0 ? Math.floor(((100 - copying) * Math.min(100, installPercent)) / 100) : 0);
    } else {
        far = all > 0 ? Math.floor((copying * Math.max(0, Math.min(copied, all))) / all) : 0;
    }

    if (far > 99) {
        far = 99;
    }

    return was > far ? was : far;
}

// How much of a set has come off its discs, in bytes, as {read, all}.
//
// By the bytes and not by how many files: a game's files are of every size,
// and two small ones of three are not two thirds of anything. A piece whose
// finished file is whole counts, since it was used and deleted. sizeOf
// answers a path with the file's size, or less than nothing when it is not
// there, as it does for setScan.
//
// leavingOut is the disc about to be read, when one is. What is already here
// from that disc is left out, because the copy counts it itself as it goes
// past it. Counted in both, a disc carried on with after a pause drew its
// bar too far: 88% where 80% had been read, seen in the pause's own tests on
// 18 December 2026, and a bar never goes back.
function howMuchOfASetIsHere(rows, joins, sizeOf, leavingOut) {
    var joined = {};
    var read = 0;
    var all = 0;
    var i, k;

    for (i = 0; i < joins.length; i++) {
        if (sizeOf(joins[i].path) === joins[i].bytes) {
            for (k = 0; k < joins[i].pieces.length; k++) {
                joined[joins[i].pieces[k]] = true;
            }
        }
    }

    for (i = 0; i < rows.length; i++) {
        all += rows[i].bytes;

        if (leavingOut > 0 && rows[i].disc === leavingOut && sizeOf(rows[i].path) === rows[i].bytes) {
            continue;
        }

        if (joined[rows[i].path] || sizeOf(rows[i].path) === rows[i].bytes) {
            read += rows[i].bytes;
        }
    }

    return { read: read, all: all };
}

// The line under the bar while the discs are read. One thing is going on as
// far as anybody at the screen is concerned, and it is the installing.
// timeLeft is howLongADiscHasLeft's answer.
function whatASetSaysAsOne(name, percent, wanting, timeLeft, anotherSets) {
    if (wanting) {
        return whichDiscToPutIn(wanting, anotherSets) + " Installing carries on by itself once it is there.";
    }

    return "Installing " + name + ". " + percent + "%." + (timeLeft ? " " + timeLeft : "");
}

// A look at how far the disc in the drive has been read, kept beside the
// others as {at, read}: one a second at most, however often the line is
// drawn, and none that goes back, as the count does for a moment between
// two files. Nothing is kept when how much was read cannot be told.
function aDiscIsLookedAt(samples, at, read) {
    var last = samples.length > 0 ? samples[samples.length - 1] : null;

    if (read >= 0 && (!last || (at - last.at >= 1000 && read >= last.read))) {
        samples.push({ at: at, read: read });
    }
}

// How long the disc in the drive has left, in words, or nothing while that
// cannot be told. bytes is what this disc brings.
//
// Of this disc and not of the game: how long somebody takes to change a disc
// is not known, and when the next one is wanted is what they need to know.
//
// Seen on two real CDs, 23 December 2026: two minutes a disc with a figure
// and no time. The images every earlier run was made from copy in seconds.
function howLongADiscHasLeft(samples, bytes) {
    return howLongAQuietInstallHasLeft(samples, bytes, 100).replace(/ left\.$/, " left on this disc.");
}

// The line under the bar once the installer runs, from what a quiet install
// says of itself (now, whatAQuietInstallSays's answer). Windows' question
// and "Nearly done" are said as they are. The figure is the whole bar's and
// not the installer's own, which would start again from nothing.
function whatASetsQuietInstallSays(name, now, percent, timeLeft) {
    var says = String(now && now.says || "");

    if (says.indexOf("Windows asks") === 0 || says.indexOf("Nearly done") >= 0) {
        return says;
    }

    return "Installing " + name + ". " + percent + "%." + (now && now.bar > 0 && timeLeft ? " " + timeLeft : "");
}

// The line under the button before anything is pressed. Nothing of copying:
// what somebody needs to know is that discs will be asked for. onDiscs is
// which of them this game is on, when others share the set with it: a game on
// two discs of four said it came on four, seen on 28 December 2026.
function whatASetSaysBeforeAsOne(scan, discs, onDiscs) {
    if (!scan || !scan.total) {
        return "This disc says it is part of a set, but its list of files is missing.";
    }

    if (scan.complete || (scan.pending && scan.ok === scan.total)) {
        return "Every disc has been read. Install finishes it.";
    }

    if (scan.ok > 0) {
        return "Part of it has been read off the discs already. Install carries on from there.";
    }

    return (onDiscs && onDiscs.length ? "It is on " + discsInWords(onDiscs) + "." : "It comes on " + discs + " discs.")
        + " Install asks for each in turn.";
}

// Whether the copy an installer was put together in is removed without
// anybody pressing anything: after a good install, when it was asked about
// in this window, and only a folder the menu may remove at all. After an
// install that failed it stays, so that trying again does not mean feeding
// every disc in a second time.
function aSetsCopyIsRemovedByItself(installed, askedHere, mayRemove) {
    return installed === true && !!askedHere && !!mayRemove;
}
