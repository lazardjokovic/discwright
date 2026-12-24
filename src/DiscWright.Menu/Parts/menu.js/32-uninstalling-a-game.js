
// ===========================================================================
// Uninstalling a game from the disc's menu.
//
// The owner, on 18 December 2026: the menu installs a game, so it takes it
// off again too, the way a game's own disc did. One small button on the
// screen of a game that is on the machine, one page that says what goes, and
// then the thing that put it there takes it away: GOG's own uninstaller for
// a game GOG's installer installed, and the folder removed for a folder of
// game files the menu copied itself.
//
// Measured on 18 December 2026, on Hollow Knight: GOG's uninstaller asked
// quietly still asks one thing, "Do you want to keep all saved games?", and
// waits for ever for the answer. That question is the person's to answer,
// so it is said beforehand that it is coming, and nothing answers it for
// them.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// What GOG's uninstaller is told: no windows of its own beyond its one
// question, and never a restart.
var QUIET_UNINSTALL_SWITCHES = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";

// Whether the Uninstall button is on a game's screen: when the big button
// says the game is on this machine, and nothing is at work.
function uninstallIsOffered(bigButtonSays, busy) {
    return !busy && (bigButtonSays === "Play" || bigButtonSays === "Open");
}

// Whether the Uninstall button stays where it is, drawn dead: on a game that
// is on the machine while an add-on or an update is at work. Left as it
// was it looked as though it would answer and did nothing; taken away,
// Exit would move up under the pointer of somebody about to press it.
function uninstallIsHeld(bigButtonSays, busy) {
    return !!busy && (bigButtonSays === "Play" || bigButtonSays === "Open");
}

// Which copy on the machine is uninstalled, and how, or null.
//
// gogs is what GOG registered that might be this game, each {name, path,
// uninstaller, dependsOn}, and ours the folders of files the menu wrote
// down, each {name, path, key}. The surest match by name, GOG's first as it
// is for playing. Never anything that depends on another game: that is an
// add-on, and its name begins with its game's. And never one of GOG's
// whose uninstaller is not there, since there is nothing to run.
//
// others are the ones another shop's installer put there, each {name, path,
// uninstaller, key, id}. Its own uninstaller takes it away, and never the
// menu: the menu did not put that folder there.
function whichCopyIsUninstalled(gogs, ours, name, exists, others) {
    var best = null, sure = 0, i, how;

    for (i = 0; i < gogs.length; i++) {
        how = howSureTheSameGame(gogs[i].name, name);

        if (how > sure && !gogs[i].dependsOn && gogs[i].uninstaller && exists(gogs[i].uninstaller)) {
            sure = how;
            best = { kind: "gog", name: gogs[i].name, folder: withoutTheLastSlash(gogs[i].path), uninstaller: gogs[i].uninstaller };
        }
    }

    // A folder of files only when its name is the surer one, which is how the
    // copy that is played is chosen. GOG's was taken whatever its name was:
    // with GOG's "X Gold" and a folder game "X" both installed, Play started
    // X and Uninstall took away X Gold.
    for (i = 0; i < ours.length; i++) {
        how = howSureTheSameGame(ours[i].name, name);

        if (how > sure && ours[i].path) {
            sure = how;
            best = { kind: "folder", name: ours[i].name, folder: withoutTheLastSlash(ours[i].path), key: ours[i].key };
        }
    }

    for (i = 0; others && i < others.length; i++) {
        how = howSureTheSameGame(others[i].name, name);

        if (how > sure) {
            sure = how;
            best = {
                kind: "another", name: others[i].name, folder: withoutTheLastSlash(others[i].path),
                key: others[i].key, uninstaller: others[i].uninstaller, id: others[i].id
            };
        }
    }

    return best;
}

// Why a folder of game files may not be removed, in words, or nothing.
//
// The folder is read out of the registry, where anything can be written,
// and it is about to be deleted with everything in it. So never a drive,
// never the person's own folder or anything it sits inside, and never
// Windows' or the folder programs are installed in.
function whyAFolderGameCannotBeRemoved(folder, home, windows, programs) {
    var where = withoutTheLastSlash(String(folder || "")).toLowerCase();
    var i, kept = [home, windows].concat(programs || []);

    if (!/^[a-z]:\\[^\\]/.test(where)) {
        return "That is not a folder the menu removes.";
    }

    for (i = 0; i < kept.length; i++) {
        var keep = withoutTheLastSlash(String(kept[i] || "")).toLowerCase();

        if (keep && (keep === where || keep.indexOf(where + "\\") === 0)) {
            return "Other things are kept in that folder, so the menu does not remove it.";
        }
    }

    return "";
}

// Whether any of these programs is running out of this folder or one under
// it. programs are the full paths of what is running, a path that could not
// be read left empty.
//
// Never a drive alone: everything on it would be "the game".
function somethingRunsOutOf(programs, folder) {
    var at = withoutTheLastSlash(String(folder || "")).toLowerCase();
    var i;

    if (at.length < 4) {
        return false;
    }

    for (i = 0; i < programs.length; i++) {
        if (String(programs[i] || "").toLowerCase().indexOf(at + BACKSLASH) === 0) {
            return true;
        }
    }

    return false;
}

// Whether the game in this folder is running now. Not when Windows will
// not say: the uninstaller is then left to find out, as it always was.
function aGameIsRunningFrom(folder) {
    var programs = [];
    var found;

    try {
        found = new Enumerator(wmiFor("cimv2").ExecQuery("SELECT ExecutablePath FROM Win32_Process"));

        for (; !found.atEnd(); found.moveNext()) {
            programs.push(found.item().ExecutablePath);
        }
    } catch (cannotAsk) {
        return false;
    }

    return somethingRunsOutOf(programs, folder);
}

// What is said in place of starting an add-on or an update on a game that
// is running, or nothing when it is not. press is what the button pressed
// says, which is what to press again.
//
// Uninstall asked this from the day a running game was seen to stop it.
// An add-on and an update, run saying nothing, write into the same folder
// and can put up no box of their own to say a file is in use, so the same
// is asked before either is started.
function whyARunningGameIsLeftAlone(name, press, running) {
    return running ? name + " is running. Close it, then press " + press + " again." : "";
}

// The page before anything is uninstalled: what goes, and from where. The
// shape every page that asks hands back. running is whether the game is
// running now.
//
// Seen through a real menu on 20 December 2026, Hollow Knight left running:
// GOG's uninstaller, run quietly, waited two minutes, removed nothing, and
// the line said it "was not allowed to start or was cancelled". Neither was
// so, and nothing told the person what to do.
function anUninstallPageSays(name, how, whyNot, running) {
    var says;

    if (!how) {
        return {
            headline: "Uninstall",
            says: "Nothing was found on this PC to uninstall " + name + " with. Apps, in Windows' Settings, can remove it.",
            go: "Uninstall", note: "", short: true
        };
    }

    if (running) {
        return {
            headline: "Uninstall",
            says: name + " is running. Close it, then press Uninstall again.",
            go: "Uninstall", note: "", short: true
        };
    }

    // What pressing the button will do, not what has been done: nothing
    // goes until Uninstall is pressed on this page.
    says = "Press Uninstall to remove " + name + " from " + how.folder + ".";

    // May, and not does: a patch brings an uninstaller of its own, which asks
    // nothing and keeps them. Seen on the owner's PC and the test machine,
    // 23 December 2026, with saves in the game's folder and outside it.
    if (how.kind === "gog") {
        says += " Its uninstaller may ask whether to keep your saved games.";
    } else if (how.kind === "another") {
        says += " Its own uninstaller opens and asks what it needs to.";
    } else if (whyNot) {
        says = name + " is in " + how.folder + ". " + whyNot;
    } else {
        says += " Everything in that folder goes, saved games kept there too.";
    }

    return { headline: "Uninstall", says: says, go: "Uninstall", note: "", short: how.kind === "folder" && !!whyNot };
}

// What a folder is called for the moment between being taken and being
// gone.
var A_FOLDER_BEING_REMOVED_ENDS = ".dwremoving";

// What is run, for the hidden job.
//
// A folder is renamed first and removed under its new name. Windows will
// not rename a folder while anything inside it is open, so a game that is
// still running, or a folder open in a window, stops it before one file is
// gone. Removing it as it stood took the files it could and left the rest:
// seen in this menu's own tests on 18 December 2026, a game with its program
// deleted and its data left, which neither plays nor says it is installed.
//
// A game off a set several share sits in its numbered folder inside one
// named for it: C:\Games\Bright Falls\01 - Bright Falls. The outer one was
// made for it and goes as well, but only empty, which rd without its /s sees
// to. Left there, seen on a real menu on 23 December 2026, it was a folder
// with a game's name and nothing in it.
function theUninstallCommand(how) {
    var taken, parts;

    if (how.kind === "gog") {
        return setQuote(how.uninstaller) + " " + QUIET_UNINSTALL_SWITCHES;
    }

    if (how.kind === "another") {
        return howAnotherShopsGameGoes(how.uninstaller);
    }

    parts = String(how.folder).split(BACKSLASH);
    taken = parts.pop() + A_FOLDER_BEING_REMOVED_ENDS;

    // What an earlier go could not remove is out of the way first: Windows
    // renames nothing onto a name that is taken, and that was said as the
    // game being in use, every time.
    return "(if exist " + setQuote(how.folder + A_FOLDER_BEING_REMOVED_ENDS)
        + " rd /s /q " + setQuote(how.folder + A_FOLDER_BEING_REMOVED_ENDS) + ") & ren "
        + setQuote(how.folder) + " " + setQuote(taken)
        + " && rd /s /q " + setQuote(how.folder + A_FOLDER_BEING_REMOVED_ENDS)
        + (/^[0-9]+ - /.test(taken) && parts.length > 1 ? " && rd " + setQuote(parts.join(BACKSLASH)) : "");
}

// The line while it goes.
function whatAnUninstallSays(name, how) {
    return "Uninstalling " + name + "."
        + (how.kind === "gog" ? " Its uninstaller may ask whether to keep your saved games."
            : how.kind === "another" ? " Its own uninstaller has the rest of the questions." : "");
}

// Whether a file in a game's folder is its uninstaller's own, which GOG's
// uninstaller takes away itself a moment after it has ended.
function isAnUninstallersOwn(fileName) {
    return /^unins[0-9]+[.](exe|dat|msg|ini)$/i.test(String(fileName));
}

// How many looks, a second apart, a folder is given to settle once its
// uninstaller has gone.
var LEFT_BEHIND_SETTLES_WITHIN = 5;

// Whether what an uninstaller left can be counted and said: the folder holds
// what it held a look ago and nothing of the uninstaller's own, or has been
// looked at often enough. before and now are {files, bytes, own}, own being
// how many of the uninstaller's own files are there still, before nothing on
// the first look, and looks how many there have been, this one counted.
//
// Seen through a real menu on 20 December 2026, Metro Exodus with both its
// add-ons: counted the moment the uninstaller ended, the line said "2 files
// (1 MB) are left", and two seconds later one file was there. An uninstaller
// that has gone is still clearing up after itself for a moment.
//
// And it can stand still while it does. Watched on the test machine, 23
// December 2026, Martian Dreams: its program went, nothing changed for two
// and a half seconds, and then five files went at once with its own
// unins000.ini. Two looks in that stillness were alike, and the line said 164
// files where 160 were left.
//
// Nothing there, or a folder that cannot be read, has nothing to wait for:
// nothing is said of either.
function whatWasLeftBehindHasSettled(before, now, looks) {
    if (!now || !(now.files > 0) || looks >= LEFT_BEHIND_SETTLES_WITHIN) {
        return true;
    }

    return !(now.own > 0) && !!before && before.files === now.files && before.bytes === now.bytes;
}

// What is said of what an uninstaller left in the game's folder, or nothing
// when it left nothing. left is {files, bytes}.
//
// GOG's uninstaller takes away what its installer put there and leaves the
// rest: measured on the test machine, 19 December 2026, two files of Hollow
// Knight, about 10 MB of each older game and 112 MB of Metro Exodus. The
// menu said "is uninstalled" and no more, which is true of the game and
// leaves somebody wondering what the folder still on the drive is.
function whatWasLeftBehindSays(left, folder) {
    if (!left || !(left.files > 0)) {
        return "";
    }

    return " " + (left.files === 1 ? "1 file" : left.files + " files")
        + (left.bytes >= 1024 ? " (" + bytesInWords(left.bytes) + ")" : "")
        + (left.files === 1 ? " is" : " are") + " left in " + folder + ".";
}

// What an uninstall left, as {uninstalled, says}. stillThere is whether
// the copy is still on the machine: GOG's by its registry, a folder by the
// folder. left is what is still in a GOG game's folder, {files, bytes},
// when anybody looked. stayed is whether a folder of files was taken and
// not all of it would go: said, since nothing else ever would.
function whatAnUninstallLeft(name, how, stillThere, left, stayed) {
    if (!stillThere) {
        return {
            uninstalled: true,
            says: name + " is uninstalled."
                + (how.kind !== "folder" ? whatWasLeftBehindSays(left, how.folder)
                    : stayed ? " Some of its files would not go. They are in " + how.folder + A_FOLDER_BEING_REMOVED_ENDS + "." : "")
        };
    }

    if (how.kind !== "folder") {
        return {
            uninstalled: false,
            says: name + " was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again."
        };
    }

    return {
        uninstalled: false,
        says: name + " was not removed completely. Something in " + how.folder + " is in use: close the game and press Uninstall again."
    };
}

// What there is on this machine to uninstall the game with, or null.
function whatThereIsToUninstall(name) {
    var UNDER_LOCAL_MACHINE = 0x80000002;
    var bases = ["SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "Games",
                 "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "Games"];
    var files, registry, at, ids, which, key, found, gogs = [], ours = [];

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        registry = wmiFor("default").Get("StdRegProv");
    } catch (noRegistry) {
        return null;
    }

    for (at = 0; at < bases.length; at++) {
        ids = keysUnder(registry, UNDER_LOCAL_MACHINE, bases[at]);

        for (which = 0; which < ids.length; which++) {
            key = bases[at] + BACKSLASH + ids[which];
            found = oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "gameName");

            if (found && isTheSameGame(found, name)) {
                gogs.push({
                    name: found,
                    path: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "path"),
                    uninstaller: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "uninstallCommand"),
                    dependsOn: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "dependsOn")
                });
            }
        }
    }

    ids = keysUnder(registry, UNDER_THE_PERSONS_OWN_KEY, WHERE_FOLDER_GAMES_ARE_WRITTEN);

    for (which = 0; which < ids.length; which++) {
        key = WHERE_FOLDER_GAMES_ARE_WRITTEN + BACKSLASH + ids[which];
        found = oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, "gameName");

        if (found && isTheSameGame(found, name)) {
            ours.push({ name: found, path: oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, "path"), key: key });
        }
    }

    return whichCopyIsUninstalled(
        gogs, ours, name, function (path) { return files.FileExists(path); }, theOtherGamesToUninstall(registry, name));
}

// Whether what was to be uninstalled is still on the machine.
function aCopyIsStillThere(how) {
    var still;

    try {
        if (how.kind === "folder") {
            return new ActiveXObject("Scripting.FileSystemObject").FolderExists(how.folder);
        }

        if (how.kind === "another") {
            return !!whatItsEntrySays(wmiFor("default").Get("StdRegProv"), how.id, "UninstallString");
        }

        still = whatThereIsToUninstall(how.name);

        return !!still && still.kind === "gog" && still.uninstaller === how.uninstaller;
    } catch (cannotTell) {
        return true;
    }
}

// Takes a folder of files the menu wrote down out of the registry again,
// and answers whether it could.
function forgetAFolderGame(key) {
    var asking;

    try {
        asking = wmiFor("default").Get("StdRegProv");

        var how = asking.Methods_.Item("DeleteKey").InParameters.SpawnInstance_();

        how.hDefKey = UNDER_THE_PERSONS_OWN_KEY;
        how.sSubKeyName = key;

        return asking.ExecMethod_("DeleteKey", how).ReturnValue === 0;
    } catch (wouldNotGo) {
        return false;
    }
}

// Why this folder of files may not be removed on this machine, or nothing.
function whyThisFolderGameStays(folder) {
    var shell;

    try {
        shell = new ActiveXObject("WScript.Shell");

        return whyAFolderGameCannotBeRemoved(
            folder,
            shell.ExpandEnvironmentStrings("%USERPROFILE%"),
            shell.ExpandEnvironmentStrings("%SystemRoot%"),
            [shell.ExpandEnvironmentStrings("%ProgramFiles%"), shell.ExpandEnvironmentStrings("%ProgramFiles(x86)%"),
             shell.ExpandEnvironmentStrings("%ProgramData%")]);
    } catch (cannotTell) {
        return "The menu could not tell whether that folder is safe to remove.";
    }
}
