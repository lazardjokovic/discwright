
// ===========================================================================
// An update installed quietly.
//
// A game's patches are one Update button, and pressing it opened GOG's
// patcher in front of the menu, once for every patch: a window each, with a
// button to press and another to close. The owner, on 17 December 2026, asked
// that an update install from the disc's menu the same way the game does.
//
// So a chain of patches the disc says are GOG's is run saying nothing, one
// after the other, with the game's bar and the game's words. Measured on the
// test machine on 19 December 2026 with Hollow Knight at 1.5.12618 and its
// patch to 1.5.12620: run with the switches a game is, it showed no window,
// left 0 after 43 seconds, and left the game the same, file for file, as
// 1.5.12620 from its own installer. Run again on the patched game it left 1
// in a second and a half and changed nothing.
//
// A patch is for one version of a game and no other. GOG names its patches
// by the version they start from and the one they end at, and writes the
// version installed into the registry, so the menu begins at the patch that
// is for the game as it is, and runs none at all for a game that is already
// where the last one ends. Where the names do not say, every patch is tried
// in order: one that is not for this version refuses in a second.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Whether the Update button runs its patches without their own windows:
// every one of them is one the disc says can be, and none has broken that
// way while this menu was open.
function anUpdateInstallsQuietly(chain) {
    var i;

    if (!chain || chain.length === 0) {
        return false;
    }

    for (i = 0; i < chain.length; i++) {
        if (!anAddOnInstallsQuietly(chain[i])) {
            return false;
        }
    }

    return true;
}

// The two versions in a patch's own name, as { from, to }, in small letters
// with the underscores GOG puts for spaces, or nothing when it is not named
// GOG's way. from has the game's name in front of it: nothing says where
// the name ends and the version begins.
function theVersionsInAPatchsName(runs) {
    var file = String(runs || "").split("/").pop().split(BACKSLASH).pop().toLowerCase();
    var found = /^patch_(.+)_\(\d+\)_to_(.+)_\(\d+\)\.exe$/.exec(file);

    return found ? { from: found[1], to: found[2] } : null;
}

// A version as the registry has it, written the way a patch's name would.
function aVersionAsAPatchsNameHasIt(version) {
    return String(version === null || version === undefined ? "" : version)
        .toLowerCase().replace(/^\s+|\s+$/g, "").replace(/\s+/g, "_");
}

// Which patch of the chain the update begins at, for a game at the version
// installed: its place in the chain, the chain's length when the game is
// already where the last patch ends, and -1 when the names do not say.
//
// The last patch that starts from this version, should two say they do.
function whereAQuietUpdateBegins(chain, installed) {
    var version = aVersionAsAPatchsNameHasIt(installed), ending = "_" + version, i, names;

    if (!chain || chain.length === 0 || version.length === 0) {
        return -1;
    }

    for (i = chain.length - 1; i >= 0; i--) {
        names = theVersionsInAPatchsName(chain[i].runs);

        if (names && names.from.length > ending.length
                && names.from.substring(names.from.length - ending.length) === ending) {
            return i;
        }
    }

    names = theVersionsInAPatchsName(chain[chain.length - 1].runs);

    return names && names.to === version ? chain.length : -1;
}

// What one patch left: "applied" when what GOG says of the game's version
// changed, "refused" when nothing changed and it never began, and "broke"
// when nothing changed and it had begun.
//
// Never began is what a patch for another version looks like, and what No
// to Windows' question looks like: neither leaves anything to tell them
// apart by.
//
// And one more, "gone": its file cannot be reached any more, so the disc was
// taken out.
function whatAQuietPatchLeft(changed, code, read, discOut) {
    if (changed) {
        return "applied";
    }

    if (discOut) {
        return "gone";
    }

    return aQuietInstallNeverBegan(code, read) ? "refused" : "broke";
}

// Whether the next patch is run after this one. After one that applied,
// always. After one that refused, only when the names did not say where to
// begin: then it is taken as a patch for another version, and the next is
// tried. Never after one that broke.
function aQuietUpdateGoesOn(left, knewWhereToBegin) {
    return left === "applied" || (left === "refused" && !knewWhereToBegin);
}

// How few steps an update may take and still be given a figure. Under
// this the bar would stand still and then jump: of the seven patches read
// on 19 December 2026, three take 2 or 4 steps.
var QUIET_UPDATE_STEPS_FOR_A_FIGURE = 20;

// How many steps the patches of a chain take between them, from the one
// the update begins at, or 0 when that cannot be said: one of them does
// not say, or they are too few.
//
// A patch reads the game it changes and not itself: measured, 355 MB for a
// patch of 4 MB, so what it has read says nothing of how far it is. What it
// writes into its log does. The disc says how many pieces each patch takes
// out of itself, counted in the patch when the disc was made, and the patch
// writes a line for each as it goes.
function theStepsAQuietUpdateTakes(chain, first) {
    var all = 0, i, steps;

    for (i = first; chain && i < chain.length; i++) {
        steps = Number(chain[i].steps) || 0;

        if (!(steps > 0)) {
            return 0;
        }

        all += steps;
    }

    return all >= QUIET_UPDATE_STEPS_FOR_A_FIGURE ? all : 0;
}

// The steps of the patches that have gone already, from the one the update
// began at to the one before this. One that was passed over counts as gone:
// it is one bar for the whole update, and it never goes back.
function theStepsOfThePatchesBefore(chain, first, at) {
    var all = 0, i;

    for (i = first; chain && i < at && i < chain.length; i++) {
        all += Number(chain[i].steps) || 0;
    }

    return all;
}

// The whole command for a patch: as an add-on's, and a log where the menu
// is going to read how far it is.
function theQuietPatchCommand(run, log) {
    return theQuietAddOnCommand(run) + (log ? " /LOG=" + setQuote(log) : "");
}

// How many steps a patch's log shows it has taken: the lines that say it
// took a piece out of itself, under a name of thirty-two letters. -1 for a
// log that could not be read, which is not the same as none yet.
//
// Only whole lines, because the patch is writing the last one. And whatever
// stands before the name, because that is somebody's own folder and may
// have spaces in it.
function theStepsInAPatchsLog(text) {
    var lines;

    if (text === null || text === undefined) {
        return -1;
    }

    lines = String(text).match(/Extracting temporary file: [^\r\n]*\\[0-9a-f]{32}\r?\n/g);

    return lines ? lines.length : 0;
}

// How far an update is, out of a hundred, or -1 when there is no saying.
// done is the steps taken, of how many, readable whether the log could be
// read this time, and before what was said last.
//
// Never backwards. And no figure at all only while nothing has ever been
// read: a log that cannot be read once in the middle leaves the bar where
// it was.
function howFarAQuietUpdateIs(done, of, readable, before) {
    var percent;

    if (!(of > 0)) {
        return -1;
    }

    if (!readable && !(done > 0) && !(before > 0)) {
        return -1;
    }

    percent = Math.max(0, Math.min(100, Math.floor(100 * done / of)));

    return before > percent ? before : percent;
}

// What is said while a patch runs, as the bar and the line under it. at is
// which patch of how many, counted from nought, percent
// howFarAQuietUpdateIs's answer, and timeLeft the words for how long.
//
// With a figure it is one bar for the whole update, however many patches,
// and the line does not count them. Without one the bar only shows that
// something is going on, and which patch of how many is all there is to say.
function whatAQuietUpdateSays(name, at, of, workers, read, percent, timeLeft) {
    var sofar = percent > 0 ? percent : 0;

    if (workers === 0 && read < 1048576) {
        return { bar: sofar, says: "Starting the update." };
    }

    if (workers < 2 && read < QUIET_BEGUN_AT) {
        return { bar: sofar, says: "Windows asks whether the update may make changes. Updating starts when you say Yes." };
    }

    if (!(percent >= 0)) {
        return { bar: -1, says: "Updating " + name + "." + (of > 1 ? " Update " + (at + 1) + " of " + of + "." : "") };
    }

    if (percent >= 100) {
        return { bar: 100, says: "Updating " + name + ". Nearly done." };
    }

    return { bar: percent, says: "Updating " + name + ". " + percent + "%." + (timeLeft ? " " + timeLeft : "") };
}

// Where a patch is told to write its log: a file of the menu's own, in the
// person's temporary folder.
function whereAPatchsLogGoes() {
    var shell = new ActiveXObject("WScript.Shell");

    return onTheDisc(
        shell.ExpandEnvironmentStrings("%TEMP%"),
        "dwpatch_" + (new Date()).getTime() + "_" + Math.floor(Math.random() * 1000000) + ".log").split("/").join(BACKSLASH);
}

// What a patch has written into its log so far: nothing before there is
// one, and null when it cannot be read.
//
// Read while the patch writes it. Seen through a real menu on 19 December
// 2026: the patch runs with Windows' leave and the menu without, and the
// menu read the log every second of the 50, in 5 thousandths at the most.
function aPatchsLogSoFar(path) {
    var files, stream, all;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FileExists(path)) {
            return "";
        }

        stream = files.OpenTextFile(path, 1, false);
        all = stream.AtEndOfStream ? "" : stream.ReadAll();
        stream.Close();

        return all;
    } catch (cannotRead) {
        return null;
    }
}

// The log is the menu's own and nobody is left to read it.
function forgetAPatchsLog(path) {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");

        if (path && files.FileExists(path)) {
            files.DeleteFile(path, true);
        }
    } catch (leaveIt) { }
}

// The version an Update button says it goes to, or nothing: the button's
// words without "Update to".
function whereAnUpdateGoesTo(buttonSays) {
    var says = String(buttonSays || "");

    return says.indexOf("Update to ") === 0 ? says.substring("Update to ".length) : "";
}

// What is said when a game is already where its update ends, and nothing
// was run.
function aGameAlreadyUpdatedSays(name, to) {
    return name + " is already at " + (to.length > 0 ? to : "the version this update goes to") + ". There is nothing to update.";
}

// What a quiet update left, as { updated, says }. applied is how many
// patches changed the game, toTheEnd whether the last of the chain was one
// of them, and last what the last one run left.
function whatAQuietUpdateLeft(name, to, applied, toTheEnd, last) {
    if (applied > 0 && toTheEnd) {
        return { updated: true, says: name + " is updated" + (to.length > 0 ? " to " + to : "") + "." };
    }

    if (applied > 0) {
        return {
            updated: true,
            says: name + " is updated, but not all the way. "
                + (last === "broke" ? "The last update stopped part way."
                    : last === "gone" ? "The disc was taken out."
                    : "The last update did not start.")
                + " Its button tries again."
        };
    }

    if (last === "gone") {
        return {
            updated: false,
            says: name + " was not updated, because the disc was taken out. Put the disc back in, and its button tries again."
        };
    }

    if (last === "broke") {
        return {
            updated: false,
            says: name + " was not updated. The update stopped part way. Its button opens GOG's own updater, which says more."
        };
    }

    return {
        updated: false,
        says: name + " was not updated. The update is for another version of it, or it was not allowed to start."
    };
}

// What GOG's installers say of every game on this machine, as a list of
// { id, name, version }, the version with the number of its build beside
// it. Empty when it cannot be asked.
function theGamesGogKnows() {
    var UNDER_LOCAL_MACHINE = 0x80000002;
    var bases = ["SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "Games",
                 "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "Games"];
    var games = [], registry, at, ids, which, key;

    try {
        registry = wmiFor("default").Get("StdRegProv");
    } catch (noRegistry) {
        return games;
    }

    for (at = 0; at < bases.length; at++) {
        ids = keysUnder(registry, UNDER_LOCAL_MACHINE, bases[at]);

        for (which = 0; which < ids.length; which++) {
            key = bases[at] + BACKSLASH + ids[which];
            games.push({
                id: at + ":" + ids[which],
                name: String(oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "gameName") || ""),
                version: String(oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "ver") || ""),
                build: String(oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "buildId") || "")
            });
        }
    }

    return games;
}

// The version and build of each, by the number GOG knows it by: what is
// compared before a patch and after it, the way the dates are for an add-on.
function theVersionsGogHas(games) {
    var there = {}, i;

    for (i = 0; i < games.length; i++) {
        there[games[i].id] = games[i].version + " " + games[i].build;
    }

    return there;
}

// The version GOG says is installed of the game the disc calls match, or
// nothing when it says none. Of two it could be, the surest by its name,
// which is the one Play starts: the first listed was another edition's, and
// the updates were counted from there.
function theVersionInstalledOf(games, match) {
    var best = "", sure = 0, i, how;

    for (i = 0; i < games.length; i++) {
        how = games[i].name.length > 0 && games[i].version.length > 0 ? howSureTheSameGame(games[i].name, match) : 0;

        if (how > sure) {
            sure = how;
            best = games[i].version;
        }
    }

    return best;
}
