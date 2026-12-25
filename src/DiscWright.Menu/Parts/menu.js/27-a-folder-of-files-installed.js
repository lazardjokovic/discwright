
// ===========================================================================
// A folder of game files, installed.
//
// A game that came as a folder of files, with no installer, said "Copy and
// play": Windows' folder picker with no folder offered, "% copied", and the
// game started by itself. Nothing remembered where it went, so the next time
// the disc was put in the menu offered to copy it again. The owner, on
// 17 December 2026, asked for what a game on a disc always was: an install
// bar and the folder it goes in, and no "copy and install".
//
// So it is installed like any other game. The same page asks where it goes,
// the same bar says how far it is, and where it went is written down, so the
// button says Play after and the next time the disc is put in.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Where the menu writes down the folders of files it installed: under the
// person's own key in the registry, which needs nobody's leave to write, and
// shaped as GOG shapes its own, gameName, path and exe, so one reader finds
// both. A name and not a constant in the code, so a test writes somewhere of
// its own.
var WHERE_FOLDER_GAMES_ARE_WRITTEN = "Software" + BACKSLASH + "DiscWright" + BACKSLASH + "Games";
var UNDER_THE_PERSONS_OWN_KEY = 0x80000001;

// Whether a game is a folder of files, with nothing on the disc to install
// it: the menu puts it on the machine itself.
function isAFolderOfFiles(game) {
    return !!game && !(game.runs && String(game.runs).length > 0);
}

// The folder games go in when a folder of files is installed: the one
// somebody picked on this page while the menu has been open, or where the
// last one went if that drive can still take a game, or Games in the
// person's own folder.
//
// Their own folder and not where GOG's installers put theirs, because this
// is copied by the menu, which runs as the person and may write nothing
// under C:\Program Files, and because a game in a folder it cannot write to
// cannot save, which is the reason it comes off the disc at all.
function whereFolderGamesGo(picked, lastWent, canTake, home) {
    if (picked && String(picked).length > 0) {
        return withoutTheLastSlash(picked);
    }

    if (lastWent && String(lastWent).length > 0 && canTake(withoutTheLastSlash(lastWent))) {
        return withoutTheLastSlash(lastWent);
    }

    return (home && String(home).length > 0 ? withoutTheLastSlash(home) : "C:") + BACKSLASH + "Games";
}

// The page before a folder of files is installed: where it goes and whether
// it fits, in the sentences a quiet install's page uses. bytes is what the
// files on the disc come to, which is what the game takes. free is -1 when
// it cannot be told, and whyNot is whyAGameCannotGoThere's answer.
//
// No line about a licence: there is no installer here whose licence the
// quiet mode would have stepped over.
function aFolderInstallPageSays(name, folder, bytes, free, whyNot) {
    var short = !whyNot && free >= 0 && bytes > 0 && free < bytes;
    var says = "It goes in " + folder + ".";

    if (whyNot) {
        says += " " + whyNot + " Change folder picks another place.";
    } else if (short) {
        says += " That drive has " + bytesInWords(free) + " free and the game needs " + bytesInWords(bytes)
            + ". Change folder picks another place.";
    } else if (bytes > 0) {
        says += " It needs " + bytesInWords(bytes)
            + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    }

    return { headline: "Install", says: says, go: "Install", note: "", short: !!whyNot || short };
}

// The line under the bar and where the bar stands, as {bar, says}, while a
// folder of files is installed. percent is how much of it is on the machine,
// never backwards, and timeLeft howLongAQuietInstallHasLeft's answer.
//
// At the end there is nothing to count: the last file is closing and every
// file is looked for. Seen through a real menu on 18 December 2026, 9 GB in
// 453 files: the line said "99%." for fifty seconds, and "Nearly done" is
// what that is.
function whatAFolderInstallSays(name, percent, before, timeLeft) {
    var bar = Math.max(0, Math.min(100, Math.floor(Number(percent) || 0)));

    if (before > bar) {
        bar = before;
    }

    if (bar >= 99) {
        return { bar: bar, says: "Installing " + name + ". Nearly done." };
    }

    return {
        bar: bar,
        says: "Installing " + name + ". " + bar + "%." + (timeLeft ? " " + timeLeft : "")
    };
}

// What installing a folder of files left, as {installed, says}.
//
// bad is how many files would not copy, missing the first that is not where
// it should be, and remains what became of a copy that is not whole:
// "removed", "there", or nothing. A game that is not whole is not installed:
// one that runs with a file missing fails somewhere later, and nobody
// connects that to the disc. stuck is how many files are still read-only,
// plays whether the disc knows what starts the game, and written whether
// where it went could be written down.
function whatAFolderInstallLeft(name, folder, bad, missing, stuck, plays, remains, written) {
    var says;

    if (bad > 0 || missing) {
        says = name + " was not installed. "
            // What would not copy is the cause, and a file that is not
            // there the sign of it, so the cause is what is said.
            + (bad > 0
                ? bad + " of its files would not copy off the disc."
                : "Some of it did not arrive from the disc, starting with " + missing + ".");

        if (remains === "removed") {
            says += " What had been copied was removed.";
        } else if (remains === "there") {
            says += " What was copied is still in " + folder + ".";
        }

        return { installed: false, says: says + " Install tries again." };
    }

    if (!written) {
        // Whole, and nothing to find it by the next time. Said, so that the
        // button offering to install it again is no surprise.
        says = name + " is in " + folder + ". Windows would not let the menu write down where, so it is started from that folder.";
    } else {
        says = name + " is installed in " + folder + ". " + (plays ? "Play starts it." : "Open shows its folder.");
    }

    // Said rather than swallowed. A game whose files are still read-only
    // runs and then cannot save, and that is a fault nobody would connect to
    // a disc they installed from an hour earlier.
    if (stuck > 0) {
        says += " " + stuck + (stuck === 1 ? " of its files is" : " of its files are")
            + " still read-only, so it may not be able to save: clearing Read-only in the folder's Properties mends that.";
    }

    return { installed: !!written, says: says };
}

// What is written down about a folder of files once it is installed, as
// {key, gameName, path, exe}. gameName is the name the game is looked up by,
// which a rename on the disc never touches. exe is what starts it, or nothing
// when nobody picked that when the disc was made: then its folder is what
// there is to open.
//
// goesIn is the folder of games the next one is offered. Beside this one, as
// a rule. On a set several games share the files are one folder further in,
// and top is the folder the game was put in: without it the second game was
// offered a place inside the first one's folder, and the third inside both.
function whatIsWrittenOfAFolderGame(game, folder, top) {
    var name = String(game.match || game.name);
    var plays = game.plays && String(game.plays).length > 0
        ? String(onTheDisc(folder, game.plays)).split("/").join(BACKSLASH)
        : "";

    return {
        // A key's name may hold no backslash, and a game's folder name
        // already holds nothing else Windows refuses.
        key: WHERE_FOLDER_GAMES_ARE_WRITTEN + BACKSLASH + folderNameFor(name).split(BACKSLASH).join(" "),
        gameName: name,
        path: withoutTheLastSlash(folder),
        exe: plays,
        goesIn: withoutTheLastSlash(top || folder).replace(/[\\][^\\]*$/, "")
    };
}

// Writes it down, and where games went, and answers whether it could.
function writeAFolderGameDown(written) {
    var shell, at = "HKCU" + BACKSLASH + written.key + BACKSLASH;

    try {
        shell = new ActiveXObject("WScript.Shell");
        shell.RegWrite(at + "gameName", written.gameName, "REG_SZ");
        shell.RegWrite(at + "path", written.path, "REG_SZ");
        shell.RegWrite(at + "exe", written.exe, "REG_SZ");
        shell.RegWrite("HKCU" + BACKSLASH + WHERE_FOLDER_GAMES_ARE_WRITTEN + BACKSLASH + "GamesGoIn",
            written.goesIn, "REG_SZ");
        return true;
    } catch (wouldNotWrite) {
        return false;
    }
}

// The folder of games the last folder of files went into, or nothing.
function whereTheLastFolderGameWent() {
    try {
        return String(new ActiveXObject("WScript.Shell").RegRead(
            "HKCU" + BACKSLASH + WHERE_FOLDER_GAMES_ARE_WRITTEN + BACKSLASH + "GamesGoIn"));
    } catch (neverWritten) {
        return "";
    }
}

// The person's own folder, or nothing.
function thePersonsOwnFolder() {
    try {
        return String(new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%USERPROFILE%"));
    } catch (noShell) {
        return "";
    }
}

// The folders of files the menu installed that might be this game, each
// shaped as whereTheGameIs shapes one of GOG's, and marked as ours.
function theFolderGamesWrittenDown(registry, match) {
    var ids = keysUnder(registry, UNDER_THE_PERSONS_OWN_KEY, WHERE_FOLDER_GAMES_ARE_WRITTEN);
    var found = [], which, key, name;

    for (which = 0; which < ids.length; which++) {
        key = WHERE_FOLDER_GAMES_ARE_WRITTEN + BACKSLASH + ids[which];
        name = oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, "gameName");

        if (!name || !isTheSameGame(name, match)) {
            continue;
        }

        found.push({
            ours: true,
            ofFiles: true,
            name: name,
            path: oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, "path"),
            exe: oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, "exe")
        });
    }

    return found;
}
