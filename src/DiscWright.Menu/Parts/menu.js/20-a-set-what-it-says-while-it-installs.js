// What the one big button says on a disc of a set.
//
// "Install, disc 2 of 3" and nothing about copying, because from the
// person's side that is what it does: the copying is how the install works
// rather than what they came to do. "Install" alone once every file is in
// the folder, and "Play" once the game is on the machine.
// verb is what the game's own button would say on one disc, "Install" for
// a game with an installer and "Copy and play" for a folder of files, so a
// folder of files split across discs says "Copy and play, disc 1 of 2" and
// not something about installing that never happens.
function restoreButtonSays(scan, discIn, discsInSet, installed, verb) {
    if (installed === true) {
        return "Play";
    }

    // One word, whichever disc is in and however many there are. It said
    // "Install disc 1 of 2" from 2026-11-10, and on 18 December 2026 the
    // owner settled it: a game on several discs always says "Install". Which
    // disc is wanted is the line's to say, and the title's.
    return verb || "Install";
}

// The disc being waited for, and what is wrong with the one in the drive
// when that is a disc of another set: its label may well say the right
// number, so "Put disc 3 in" alone would read as nothing having happened.
function whichDiscToPutIn(wanting, anotherSets) {
    return anotherSets
        ? "That disc is from another set. Put disc " + wanting + " of this set in."
        : "Put disc " + wanting + " in.";
}

// Opens the tray the disc is in, so that "put disc 2 in" arrives with the
// drive already open and disc 1 already out. Through Windows Media Player's
// control, which has been on every Windows since XP and is the one eject
// a script can ask for without a console. False when it could not, which
// is not a failure: the person opens the tray themselves, as before.
function ejectTheDisc(discRoot) {
    var letter = String(discRoot || "").substring(0, 2).toUpperCase();
    var player, drives, i, drive;

    if (!/^[A-Z]:$/.test(letter)) {
        return false;
    }

    try {
        player = new ActiveXObject("WMPlayer.OCX");
        drives = player.cdromCollection;

        for (i = 0; i < drives.count; i++) {
            drive = drives.item(i);

            if (String(drive.driveSpecifier).toUpperCase() === letter) {
                drive.eject();
                return true;
            }
        }
    } catch (noPlayer) {
    }

    return false;
}

// Whether a process of that name is running, which is how the menu knows
// the installer it started is still going. By name rather than by the
// process it started, because a GOG installer asks for elevation and the
// elevated process is not the one the menu was handed.
//
// An .msi is no program: Windows' own msiexec runs it, and goes on running
// for minutes after as a service of its own. The one that counts was told the
// file's name when it was started.
function installerIsRunning(exeName) {
    var wmi, found, name = String(exeName).toLowerCase();

    try {
        wmi = wmiFor("cimv2");

        if (/[.]msi$/.test(name)) {
            found = new Enumerator(wmi.ExecQuery("SELECT CommandLine FROM Win32_Process WHERE Name = 'msiexec.exe'"));

            for (; !found.atEnd(); found.moveNext()) {
                if (String(found.item().CommandLine || "").toLowerCase().indexOf(name) >= 0) {
                    return true;
                }
            }

            return false;
        }

        found = wmi.ExecQuery("SELECT ProcessId FROM Win32_Process WHERE Name = '" + String(exeName).replace(/'/g, "''") + "'");

        return found.Count > 0;
    } catch (cannotAsk) {
        return false;
    }
}

// When the menu stops waiting for the installer: once it has been seen
// running and is gone, or after five looks without ever seeing it, which
// is an installer that refused to start or finished inside ten seconds.
function whenTheInstallerIsDone(seenRunning, running, polls) {
    return !running && (seenRunning || polls >= 5);
}

// The line under the buttons while the installer runs, and after.
function whatInstallingSays(name) {
    return "Installing " + name + ". This menu waits for the installer and says when it is done.";
}

// copyBytes and folder say what the set left on the hard drive, when it
// left anything: the whole game, copied off the discs so that it could be
// installed. Installed, it is not needed any more, and the line says so
// beside a button that removes it. Nothing is removed without that press.
function whatTheInstallerLeft(installed, name, copyBytes, folder) {
    if (!installed) {
        return "The installer closed, and " + name + " is not on this machine. Install runs it again.";
    }

    if (copyBytes > 0 && folder) {
        return name + " is installed. Play starts it. The " + bytesInWords(copyBytes)
            + " copied to " + folder + " is not needed any more.";
    }

    return name + " is installed. Play starts it.";
}

// A size the way a person says it. Whole numbers of MB, one decimal of GB.
function bytesInWords(bytes) {
    if (bytes >= 1073741824) {
        return (Math.round(bytes / 107374182.4) / 10) + " GB";
    }

    if (bytes >= 1048576) {
        return Math.round(bytes / 1048576) + " MB";
    }

    if (bytes >= 1024) {
        return Math.round(bytes / 1024) + " KB";
    }

    return bytes + " bytes";
}

function removeTheCopyButtonSays(bytes) {
    return "Remove the copy, " + bytesInWords(bytes);
}

// Whether a folder is one this menu made and may remove: a drive root is
// not, the person's profile is not, and nothing is unless it is named the
// way the menu names one, "<game> installer" anywhere below a drive, or a
// folder directly under Games, where menus before 2026-11-10 put them. The
// guard between a button and somebody's files.
function mayRemoveTheCopy(dir) {
    var parts = String(dir || "").split("/").join(BACKSLASH).split(BACKSLASH);
    var last;

    while (parts.length && parts[parts.length - 1] === "") {
        parts.pop();
    }

    if (parts.length < 2) {
        return false;
    }

    last = parts[parts.length - 1];

    if (/ installer$/i.test(last) && last.length > " installer".length) {
        return true;
    }

    return parts.length >= 3 && parts[parts.length - 2].toLowerCase() === "games" && last.length > 0;
}

// Whether the game itself is in that folder, or is that folder. where is
// whereTheGameIs's answer.
function theGameLivesIn(dir, where) {
    var at = withoutTheLastSlash(String(dir || "").split("/").join(BACKSLASH)).toLowerCase() + BACKSLASH;
    var homes = where ? [where.dir, where.exe] : [];
    var i, home;

    for (i = 0; i < homes.length; i++) {
        home = String(homes[i] || "").split("/").join(BACKSLASH).toLowerCase() + BACKSLASH;

        if (home.length > 1 && home.indexOf(at) === 0) {
            return true;
        }
    }

    return false;
}

// Whether the copy in dir may be offered for removal, and removed, for this
// game. Never for a folder of game files, whose copy is the game, and never
// a folder the installed game is in, whatever kind it is.
//
// The name of the folder alone was enough before a folder of files counted
// as installed. After that a folder game on a set several games share was
// offered as "Remove the copy" when its screen was opened again, because it
// goes in a folder under Games, and the press deleted the game with its
// saves. Found by reading, 23 December 2026, before any release had it.
function theCopyOfAGameMayGo(dir, game, where) {
    return mayRemoveTheCopy(dir) && !isAFolderOfFiles(game) && !theGameLivesIn(dir, where);
}

// Moves this program's own working folder out of dir when it is in it, to
// the folder above. Windows will not remove a folder a running program is
// standing in, and "Permission denied" about a folder already emptied is
// what the owner met on 2026-11-10. startIt no longer leaves the menu
// standing there; this is the second lock on the same door.
function stepOutOf(dir) {
    var shell, here, there, cut;

    try {
        shell = new ActiveXObject("WScript.Shell");
        here = String(shell.CurrentDirectory).toLowerCase();
        there = String(dir).toLowerCase();

        while (there.length > 3 && there.charAt(there.length - 1) === BACKSLASH) {
            there = there.substring(0, there.length - 1);
        }

        if (here === there || here.indexOf(there + BACKSLASH) === 0) {
            cut = String(dir).replace(/[\\\/]+$/, "").lastIndexOf(BACKSLASH);
            shell.CurrentDirectory = cut > 2 ? String(dir).substring(0, cut) : String(dir).substring(0, 3);
            return true;
        }
    } catch (cannotTell) {
    }

    return false;
}

// How much is in a folder, or 0 when it is not there.
function bytesIn(files, dir) {
    try {
        return files.FolderExists(dir) ? files.GetFolder(dir).Size : 0;
    } catch (cannotTell) {
        return 0;
    }
}

// Removes the copy, and says what went wrong rather than nothing. Forced,
// because the files came off a CD and are read-only.
function removeTheCopy(files, dir) {
    if (!mayRemoveTheCopy(dir)) {
        return "That is not a folder this menu made, so it is left alone: " + dir;
    }

    stepOutOf(dir);

    try {
        if (files.FolderExists(dir)) {
            files.DeleteFolder(dir, true);
        }

        return files.FolderExists(dir) ? "Some of it would not go. It may still be open in the installer: " + dir : null;
    } catch (wrong) {
        return "The copy could not be removed: " + wrong.message;
    }
}

// One sentence about where the set stands, for the line under the buttons.
//
// It ends on what to do next rather than on a fact: "Now put disc 2 in" is
// the same information as "still needed: disc 2", said to somebody standing
// at a drive with a disc in their hand.
//
// busy says what is happening right now, when something is: copying is
// "3 of 9", joining is a file name, wanting is the disc being waited for.
function restoreSentence(scan, discIn, busy, folder) {
    var rest, i, line;

    busy = busy || {};

    if (busy.joining) {
        return "Putting " + busy.joining + " back together. On a large file this takes a few minutes.";
    }

    // Where it is going, named while it goes. The owner on 2026-11-10: "I
    // had no idea where it will be copied", and on somebody else's machine
    // it would be stranger still.
    // And how far, when the page knows: "file 2 of 2" sat still under a bar
    // the owner wanted a number beside on 2026-11-10.
    if (busy.copying) {
        return "Copying file " + busy.copying + " off this disc" + (folder ? " into " + folder : "")
            + (typeof busy.percent === "number" ? ", " + busy.percent + "%" : "") + ".";
    }

    // A disc just finished, said for a moment before the tray opens.
    if (busy.copied) {
        return busy.copied;
    }

    if (busy.wanting) {
        return whichDiscToPutIn(busy.wanting, busy.anotherSets) + " This carries on by itself once it is there.";
    }

    if (!scan || !scan.total) {
        return "This disc says it is part of a set, but its list of files is missing.";
    }

    if (scan.complete) {
        return "Every file is here" + (folder ? ", in " + folder : "") + ". Install runs the installer from there.";
    }

    if (scan.pending && scan.ok === scan.total) {
        return "Every file is here. "
            + (scan.pending === 1
                ? "One file was cut to fit and still has to be put back together."
                : scan.pending + " files were cut to fit and still have to be put back together.");
    }

    if (scan.ok === 0 && scan.bad === 0) {
        line = "Nothing is copied yet.";
    } else {
        line = scan.ok + " of " + scan.total + " files copied so far.";

        if (scan.bad > 0) {
            line += " " + scan.bad + " copied badly and will be done again.";
        }
    }

    rest = [];

    for (i = 0; i < scan.need.length; i++) {
        if (scan.need[i] !== discIn) {
            rest.push(scan.need[i]);
        }
    }

    if (scan.need.length > rest.length) {
        // This disc is one of the ones wanted.
        if (rest.length === 0) {
            line += " Install copies this disc and finishes.";
        } else if (rest.length === 1) {
            line += " Install copies this disc, then asks for disc " + rest[0] + ".";
        } else {
            line += " Install copies this disc, then asks for the rest: discs " + rest.join(", ") + ".";
        }
    } else if (scan.need.length === 1) {
        line += " Now put disc " + scan.need[0] + " in.";
    } else if (scan.need.length > 1) {
        line += " Still to come: discs " + scan.need.join(", ") + ".";
    }

    return line;
}

// How far the bar is along while a file copies.
//
// Nothing on a disc can see inside a copy that is happening: robocopy sizes
// the destination to its full length the moment it starts, so the file's
// size says nothing, and on the first real set the bar sat at nothing for
// four minutes under "Copying file 1 of 1" and then the disc was done. The
// same estimate the whole menu uses, then: the bytes finished, plus the
// seconds on the current file at the rate measured so far, and a guess of
// 8x CD before anything has been measured. Never 100.
//
// progress is what copyTheSetDisc says: done, all, startedAt in
// milliseconds and rate in bytes a second. now is the clock, handed in so a
// test can hold it still.
//
// UNLESS IT IS KNOWN. Since 2026-11-12 the copy asks Windows how many bytes
// robocopy has read (bytesReadSoFar), and when it has an answer the page is
// handed it as read, with the size of the file in flight as bytes. Then the
// number is exact: the files done, and as much of this one as has been read.
// Still never 100, for the same reason.
function restoreBarPercent(progress, now) {
    if (typeof progress.read === "number" && progress.read >= 0 && progress.all > 0) {
        var read = progress.read;

        if (typeof progress.bytes === "number" && read > progress.bytes) {
            read = progress.bytes;
        }

        var exact = Math.floor(((progress.done + read) * 100) / progress.all);

        return exact > 99 ? 99 : (exact < 0 ? 0 : exact);
    }

    var seconds = progress.startedAt > 0 ? Math.max(0, (now - progress.startedAt) / 1000) : 0;

    return percentDone(progress.done, seconds, progress.rate || startingRate(), progress.all);
}

// What the install page says before a set copies anything: where the
// installer is put back together, how much room that needs, and that the
// game's own installer asks about the game afterwards.
//
// A PAGE OF ITS OWN, since 2026-11-10, the owner's design after installing
// his Hollow Knight set: "since we have no idea to which PC the disc will be
// inserted, it should always ask where to install, like it was back in the
// day". The first answer was an OK / Cancel box, where Cancel had to mean
// "somewhere else", and the box said "copied" about something everybody
// thinks of as installing. There are two "where" questions for a set and
// this is the first of them: where the installer is joined. The game's own
// installer asks the second, so the page says so, or the same question would
// seem to come twice.
//
// scan is setScan's answer for that folder, free is the bytes free on its
// drive or -1 when that cannot be told, and discs is how many the set has.
// Returns {headline, says, go, note, short}: short is true when the drive
// cannot hold what is needed.
//
// onDiscs is given on a set several games share, and is the discs this game
// is on. "Comes on 3 discs" is true of the set there and not of the game,
// which may be on two of them, so it says which.
function installPageSays(name, folder, needBytes, free, scan, discs, onDiscs) {
    var game = String(name || "This game");
    var short = free >= 0 && free < needBytes;
    var room = "It needs " + bytesInWords(needBytes) + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    var says, go;

    if (scan && scan.complete) {
        says = "A complete copy of the installer is already in " + folder + ". Install runs it from there.";
        go = "Install";
        short = false;
    } else if (scan && scan.ok > 0) {
        says = "Part of the installer is already copied to " + folder + ". Copying carries on there. " + room;
        go = "Copy and install";
    } else {
        says = (onDiscs && onDiscs.length
                ? game + " is on " + discsInWords(onDiscs) + " of this set."
                : game + " comes on " + discs + " discs.")
            + " Its installer is copied off them and put back together in " + folder + ". " + room;
        go = "Copy and install";
    }

    if (short) {
        says += " That is not enough. Change the folder to a drive with more room.";
    }

    return {
        headline: "Where the installer goes",
        says: says,
        go: go,
        note: "Afterwards, " + game + "'s own installer asks where to install the game.",
        short: short
    };
}

// The line while the installer is being started, said before it is.
//
// Starting a 1.2 GB installer is not instant: Windows checks a file that
// size before it lets it run, and the page cannot redraw while it waits. On
// 2026-11-10 the owner looked at "Every file is here. Install runs the
// installer from there." under a grey button for twenty seconds, which reads
// like a button to press, and said a person would think it was stuck.
function startingTheInstallerSays(folder) {
    return "Starting the installer" + (folder ? " from " + folder : "")
        + ". Windows checks a file this size before it runs it, which can take a minute.";
}

// What the folder the installer is joined in is called: the game's name and
// the word installer, so nobody mistakes it for the game itself, and so the
// menu can tell a folder it made from somebody else's when it offers to
// remove the copy.
function installerFolderName(name) {
    return folderNameFor(name) + " installer";
}

// The line under the buttons once a disc of the set is copied, shown for a
// moment before the tray opens. A disc that copies in seconds, because the
// check had just read it and Windows still had it in memory, went straight
// to an open tray and read to the owner as nothing having happened.
function discCopiedSays(number, bytes, nextDisc) {
    return "Disc " + number + " is copied, " + bytesInWords(bytes) + "."
        + (nextDisc ? " Opening the tray for disc " + nextDisc + "." : "");
}

// Where to suggest putting the installer back together.
//
// The fixed drive with the most room, in a folder named after the game and
// the word installer. Not the person's profile and not Program Files: the
// disc goes into machines nobody here has seen, a set is by definition bigger
// than one disc, and Program Files wants an administrator. The name comes
// from the game and nothing else, so every disc of the set proposes the same
// folder without anything being remembered between them. It is only a
// suggestion: the install page shows it and Change folder picks anywhere.
//
// drives is a list of {letter: "D:", free: bytes}, and home is the profile
// folder, the answer when no drive can be read, so this can be worked out
// without a disk in a test.
function restoreFolderFor(home, name, drives, needBytes) {
    var folder = installerFolderName(name);
    var i, best = null;

    for (i = 0; i < drives.length; i++) {
        if (best === null || drives[i].free > best.free) {
            best = drives[i];
        }
    }

    if (best === null) {
        return onTheDisc(String(home || ""), folder);
    }

    return onTheDisc(best.letter + BACKSLASH, folder);
}

// The hard drives on this machine with how much room each has, for
// restoreFolderFor. Fixed drives only: a game put back onto a USB stick
// that is pulled out is a game gone.
function hardDrivesWithRoom(files) {
    var drives = [];
    var each, drive;

    try {
        each = new Enumerator(files.Drives);

        for (; !each.atEnd(); each.moveNext()) {
            drive = each.item();

            try {
                if (drive.DriveType === 2 && drive.IsReady) {
                    drives.push({ letter: String(drive.DriveLetter) + ":", free: drive.FreeSpace });
                }
            } catch (notReady) {
            }
        }
    } catch (noDrives) {
    }

    return drives;
}

// What the whole set needs before it is finished with, which is more than
// the discs hold: a cut file is written out whole while its pieces are all
// still there, so the high point is the set plus the largest finished file.
function setBytesNeeded(rows, joins) {
    var bytes = 0;
    var biggest = 0;
    var i;

    for (i = 0; i < rows.length; i++) {
        bytes += rows[i].bytes;
    }

    for (i = 0; i < joins.length; i++) {
        if (joins[i].bytes > biggest) {
            biggest = joins[i].bytes;
        }
    }

    return bytes + biggest;
}

