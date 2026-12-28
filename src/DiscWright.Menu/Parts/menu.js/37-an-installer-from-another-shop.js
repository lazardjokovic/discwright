
// ===========================================================================
// An installer from another shop: where the game went.
//
// GOG's installer writes the game's name, its folder and its program where
// the menu reads them. No other shop's does. Its installer opened, the game
// was installed, and the menu went on saying Install, because nothing told it
// where to look.
//
// So the menu looks at what the installer changed. What Windows would list
// under Apps is looked at before the installer starts and again when it has
// closed, and so are the shortcuts in the Start menu and on the desktop. A
// program that was not there before is the game, or says where it is. What is
// found is written down, so the next time the disc is put in Play is there.
//
// Unsure means not found. A game not found is started from the Start menu
// like any other, and Install stays; a wrong one starts something else.
//
// What is here decides, reads and writes. The page's part is in
// menu.hta.template under the same name.

// Where they are written down. Beside the folders of files the menu copied
// itself and never among them: every menu made before this one takes what is
// written there for a folder it may delete to uninstall the game.
var WHERE_OTHER_GAMES_ARE_WRITTEN = "Software" + BACKSLASH + "DiscWright" + BACKSLASH + "Installed";

// Where Windows keeps its list of what is installed: for everybody, for
// everybody as a 32 bit program, and for this person alone.
function whereProgramsAreListed() {
    var under = BACKSLASH + "Microsoft" + BACKSLASH + "Windows" + BACKSLASH + "CurrentVersion" + BACKSLASH + "Uninstall";

    return [
        { root: 0x80000002, key: "SOFTWARE" + under },
        { root: 0x80000002, key: "SOFTWARE" + BACKSLASH + "WOW6432Node" + under },
        { root: UNDER_THE_PERSONS_OWN_KEY, key: "Software" + under }
    ];
}

// Whether a name in Windows' list is something games bring with them rather
// than a game.
function comesWithAGame(name) {
    return /(redistributable|redist|runtime|directx|microsoft [.]net|visual c[+][+]|physx|openal|webview|vulkan|driver)/i.test(String(name));
}

// Whether a program is something a game brings with it rather than the game:
// its uninstaller, a setup program, a crash reporter.
function isNeverTheGameItself(path) {
    var name = String(path).split("/").join(BACKSLASH).split(BACKSLASH).pop().toLowerCase();

    return !/[.]exe$/.test(name)
        || /^(unins|uninst|au_|setup|install|vcredist|vc_redist|dxsetup|dxwebsetup|dotnet|oalinst|msiexec|rundll32|explorer)/.test(name)
        || /(uninstall|uninstaller|setup|installer|crashhandler(32|64)?|crashreporter|crashpad_handler)[.]exe$/.test(name);
}

// Whether a program is the one that uninstalls the game, by what Windows' list
// runs for that. A name does not say it: World of Padman's is unwop.exe, its
// entry took its icon from it, and Play opened the uninstaller. Found with the
// real one, 26 December 2026.
function isItsUninstaller(path, uninstaller) {
    return uninstaller.file !== "" && String(path).toLowerCase() === uninstaller.file.toLowerCase();
}

// Whether a shortcut uninstalls the game: it is called that, or does what
// Windows' list would. A game that uninstalls itself when it is told to is
// started by a shortcut that does not tell it to.
function isAShortcutToUninstall(shortcut, uninstaller) {
    return /(^|\s)(uninstall|uninstaller|deinstall|deinstallieren|d.sinstaller|desinstalar|disinstalla)(\s|$)/i.test(shortcut.name)
        || isItsUninstaller(shortcut.target, uninstaller) && (!uninstaller.args || (shortcut.args || "") === uninstaller.args);
}

// A command as Windows' list has it, as {file, args}, the file without its
// quotes. Half of them are written with a space in the path and no quotes,
// which cmd reads as a program called C:\Program.
function aCommandInTwo(command) {
    var said = String(command || "").replace(/^\s+|\s+$/g, "");
    var quoted = /^"([^"]*)"\s*(.*)$/.exec(said);
    var bare;

    if (quoted) {
        return { file: quoted[1], args: quoted[2] };
    }

    bare = /^(.*?[.]exe)(?:\s+(.*))?$/i.exec(said);

    return bare ? { file: bare[1], args: bare[2] || "" } : { file: said, args: "" };
}

// The program an icon in Windows' list is taken from: the path, without the
// number of the icon after it.
function theProgramOfAnIcon(icon) {
    return aCommandInTwo(String(icon || "").replace(/,\s*-?[0-9]+\s*$/, "")).file;
}

// The folder a path is in.
function theFolderAround(path) {
    var at = String(path || "").lastIndexOf(BACKSLASH);

    return at > 2 ? String(path).substring(0, at) : "";
}

function isInsideAFolder(path, folder) {
    var around = withoutTheLastSlash(String(folder || "")).toLowerCase();

    return around.length > 3 && String(path || "").toLowerCase().indexOf(around + BACKSLASH) === 0;
}

// Whether this is where Windows Installer keeps what is its own: its folder,
// or for a game installed for one person that person's. What an .msi leaves
// there is a picture of the game's icon, which looks like a program and starts
// nothing. Seen on the test machine, 28 December 2026: Play named it.
function isWindowsOwnPlace(path, windows) {
    return isInsideAFolder(path, windows) || /\\Microsoft\\Installer\\\{[0-9a-f-]+\}(\\|$)/i.test(String(path || ""));
}

// A name in Windows' list without the version many installers end it with:
// "Lantern Road version 1.2" and "Lantern Road 1.2.3 (64-bit)" are Lantern
// Road. A number alone is left where it is, because it may be the sequel's.
function nameWithoutItsVersion(name) {
    return String(name)
        .replace(/\s*\((x86|x64|32[- ]?bit|64[- ]?bit)\)\s*$/i, "")
        .replace(/[\s,-]+(version|ver[.]?|v)\s*[0-9][0-9a-z.-]*$/i, "")
        .replace(/[\s,-]+v?[0-9]+([.][0-9]+)+[a-z]?$/i, "");
}

// Which of what Windows lists is this game, or null. before is the list when
// the installer was started, as {id: true}, and now what it is, each
// {id, name}.
//
// What is new first: the surest by name, or the only new one there is
// whatever it is called, since an installer may well call the game something
// else. Then what was there already, by its own name and no less: installed
// over itself, a game's entry is not new.
function whichOfTheListIsTheGame(match, before, now) {
    var best = null, sure = 0, fresh = [], at, how;

    for (at = 0; at < now.length; at++) {
        if (!now[at].name || comesWithAGame(now[at].name)) {
            continue;
        }

        how = howSureTheSameGame(nameWithoutItsVersion(now[at].name), match);

        if (!before[now[at].id]) {
            fresh.push(now[at]);
            how += how > 0 ? 10 : 0;
        } else if (how < 2) {
            how = 0;
        }

        if (how > sure) {
            sure = how;
            best = now[at];
        }
    }

    return best || (fresh.length === 1 ? fresh[0] : null);
}

// The folder a program in Windows' list says it is in, or nothing. Many say
// nothing outright, and then the folder of its uninstaller is the game's, and
// the folder its icon comes from after that. Never one of Windows' own, which
// is where an .msi keeps both.
function theFolderItIsIn(entry, windows) {
    var says = [
        withoutTheLastSlash(String(entry.folder || "").replace(/^\s*"|"\s*$/g, "")),
        theFolderAround(aCommandInTwo(entry.uninstaller).file),
        theFolderAround(theProgramOfAnIcon(entry.icon))
    ];
    var at;

    for (at = 0; at < says.length; at++) {
        if (/^[a-z]:\\[^\\]/i.test(says[at]) && !isWindowsOwnPlace(says[at] + BACKSLASH, windows)) {
            return says[at];
        }
    }

    return "";
}

// The shortcut that starts the game, out of some, or null: the one called by
// the game's name, or the one program they all start.
function theShortcutToTheGame(match, shortcuts, exists, uninstaller) {
    var good = [], named = null, sure = 0, at, how;

    for (at = 0; at < shortcuts.length; at++) {
        if (isNeverTheGameItself(shortcuts[at].target) || isAShortcutToUninstall(shortcuts[at], uninstaller)
                || !exists(shortcuts[at].target)) {
            continue;
        }

        good.push(shortcuts[at]);
        how = howSureTheSameGame(shortcuts[at].name, match);

        if (how > sure) {
            sure = how;
            named = shortcuts[at];
        }
    }

    if (named) {
        return named;
    }

    for (at = 1; at < good.length; at++) {
        if (good[at].target.toLowerCase() !== good[0].target.toLowerCase()) {
            return null;
        }
    }

    return good.length > 0 ? good[0] : null;
}

// What is known of where the game went, as {name, path, exe, args, from, id},
// or null.
//
// what is {before, listed, theRest, shortcuts, hadShortcuts, windows}: the
// list before and now, what reads the rest of an entry of it, every shortcut there is, each {id, name, target, args, from}, and
// which were there before. exists asks about a file, and programsIn gives the
// programs at the top of a folder.
//
// The program is the one a shortcut starts, since that is the shop's own
// answer, with the arguments it gives. Then the one the entry's icon is taken
// from, then the only one in the folder that could be it or the one called by
// the game's name. Never the one that uninstalls it. With none of those,
// nothing is named and the menu opens the folder.
function whereAnotherShopsGameWent(match, what, exists, programsIn) {
    var entry = whichOfTheListIsTheGame(match, what.before, what.listed);
    var folder = entry ? theFolderItIsIn(what.theRest(entry), what.windows) : "";
    var uninstaller = aCommandInTwo(entry ? entry.uninstaller : "");
    var around = [], at, start, icon, all, could = [];

    for (at = 0; at < what.shortcuts.length; at++) {
        if (isWindowsOwnPlace(what.shortcuts[at].target, what.windows)) {
            continue;
        }

        // In the game's folder, whenever it was made; and with no folder to
        // go by, only one that was not there before.
        if (folder ? isInsideAFolder(what.shortcuts[at].target, folder) : !what.hadShortcuts[what.shortcuts[at].id]) {
            around.push(what.shortcuts[at]);
        }
    }

    start = theShortcutToTheGame(match, around, exists, uninstaller);

    if (start) {
        return {
            name: entry ? entry.name : start.name,
            path: folder || theFolderAround(start.target),
            exe: start.target, args: start.args || "", from: start.from || "",
            id: entry ? entry.id : ""
        };
    }

    if (!folder) {
        return null;
    }

    icon = theProgramOfAnIcon(entry.icon);

    if (!isNeverTheGameItself(icon) && !isItsUninstaller(icon, uninstaller) && isInsideAFolder(icon, folder) && exists(icon)) {
        return { name: entry.name, path: folder, exe: icon, args: "", from: "", id: entry.id };
    }

    all = programsIn(folder);

    if (all === null) {
        return null;
    }

    for (at = 0; at < all.length; at++) {
        if (!isNeverTheGameItself(all[at]) && !isItsUninstaller(folder + BACKSLASH + all[at], uninstaller)) {
            could.push(all[at]);
        }
    }

    start = could.length === 1 ? could[0] : "";

    for (at = 0; at < could.length && !start; at++) {
        if (nameAsItCompares(could[at].replace(/[.]exe$/i, "")) === nameAsItCompares(match)) {
            start = could[at];
        }
    }

    return {
        name: entry.name, path: folder,
        exe: start ? folder + BACKSLASH + start : "", args: "", from: "", id: entry.id
    };
}

// The line once the game has been found. Called by the name the installer
// gave it when that is not the disc's, because it is then only the one new
// thing there was, and somebody ought to see which.
function whereItWentSays(match, name, went) {
    var called = howSureTheSameGame(nameWithoutItsVersion(went.name), match) > 0 ? "" : " as " + went.name;

    return name + " is installed" + called + " in " + went.path + ". "
        + (went.exe ? "Play starts it." : "Open shows its folder.");
}

// ------------------------------------------------------- read and written

// What reads one string out of the registry, as a function of the root, the
// key and the value, or null when there is none.
//
// Not through WMI, as everything else here is read. A question to WMI took
// 13 milliseconds on the owner's PC, 24 December 2026, and this asks four of
// each of 340 entries: the menu stood still for 18 seconds. The shell is
// quick where there is something to read and as slow where there is not, and
// half the entries leave out half the values. So only the names are read of
// all of them, and the rest of the one that turned out to be the game.
//
// But a 32 bit menu on a 64 bit Windows asks the shell for one list and is
// handed the other. There, and only there, WMI is asked.
function aQuickReader(registry) {
    var shell = new ActiveXObject("WScript.Shell");
    var handedTheOther = shell.ExpandEnvironmentStrings("%PROCESSOR_ARCHITEW6432%") !== "%PROCESSOR_ARCHITEW6432%";

    return function (root, key, value) {
        if (handedTheOther && root !== UNDER_THE_PERSONS_OWN_KEY) {
            return oneStringFrom(registry, root, key, value);
        }

        try {
            return String(shell.RegRead(
                (root === UNDER_THE_PERSONS_OWN_KEY ? "HKCU" : "HKLM") + BACKSLASH + key + BACKSLASH + value));
        } catch (nothingThere) {
            return null;
        }
    };
}

// What Windows lists now, with its names, or the entries alone when that is
// all that is wanted, which is how it was before the installer.
function whatWindowsLists(idsAlone) {
    var places = whereProgramsAreListed(), listed = [];
    var registry, read, at, ids, which, key, id, entry;

    try {
        registry = wmiFor("default").Get("StdRegProv");
        read = aQuickReader(registry);
    } catch (noRegistry) {
        return listed;
    }

    for (at = 0; at < places.length; at++) {
        ids = keysUnder(registry, places[at].root, places[at].key);

        for (which = 0; which < ids.length; which++) {
            key = places[at].key + BACKSLASH + ids[which];
            id = (places[at].root === UNDER_THE_PERSONS_OWN_KEY ? "HKCU" : "HKLM") + BACKSLASH + key;
            entry = { id: id };

            if (!idsAlone) {
                entry.name = read(places[at].root, key, "DisplayName");
            }

            listed.push(entry);
        }
    }

    return listed;
}

// The rest of what one entry says, read into it.
function theRestOfAnEntry(entry) {
    var registry = wmiFor("default").Get("StdRegProv");

    entry.folder = whatItsEntrySays(registry, entry.id, "InstallLocation");
    entry.icon = whatItsEntrySays(registry, entry.id, "DisplayIcon");
    entry.uninstaller = whatItsEntrySays(registry, entry.id, "UninstallString");

    return entry;
}

// The folders shortcuts are put in: the Start menu's and the desktop's, this
// person's and everybody's.
function whereShortcutsArePut() {
    var folders = [], names = ["Programs", "AllUsersPrograms", "Desktop", "AllUsersDesktop"], shell, at;

    try {
        shell = new ActiveXObject("WScript.Shell");

        for (at = 0; at < names.length; at++) {
            folders.push(String(shell.SpecialFolders(names[at])));
        }
    } catch (noShell) {
    }

    return folders;
}

// Every shortcut there is, by its path. What each starts is read only when
// asked, by whatAShortcutStarts.
function theShortcutsThereAre() {
    var files, folders = whereShortcutsArePut(), found = [], at;

    function look(folder, deep) {
        var each, under;

        try {
            each = new Enumerator(files.GetFolder(folder).Files);

            for (; !each.atEnd(); each.moveNext()) {
                if (/[.]lnk$/i.test(each.item().Name)) {
                    found.push(String(each.item().Path));
                }
            }

            under = deep > 0 ? new Enumerator(files.GetFolder(folder).SubFolders) : null;

            for (; under && !under.atEnd(); under.moveNext()) {
                look(String(under.item().Path), deep - 1);
            }
        } catch (cannotRead) {
        }
    }

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
    } catch (noFiles) {
        return found;
    }

    for (at = 0; at < folders.length; at++) {
        // A desktop is where people keep whole folders: only what is on it.
        look(folders[at], at < 2 ? 4 : 0);
    }

    return found;
}

// The program behind a shortcut an .msi made the way most of them do, or
// nothing for any other shortcut. Such a one names the product and a part of
// it, and Windows works out the file when it is opened. Asked where it goes
// it answers with the icon it keeps in its own folder.
function whatAnMsisShortcutStarts(path) {
    var windows, says;

    try {
        windows = new ActiveXObject("WindowsInstaller.Installer");
        says = windows.ShortcutTarget(path);

        return says ? String(windows.ComponentPath(says.StringData(1), says.StringData(3) || theOnlyPieceOf(windows, says.StringData(1), says.StringData(2))) || "") : "";
    } catch (notOne) {
        return "";
    }
}

// The piece of the game a shortcut means when it says only which part of the
// product: with one piece in the part, Windows leaves out which. The package
// Windows keeps of everything it installed says it.
function theOnlyPieceOf(windows, product, part) {
    var asked = windows.OpenDatabase(windows.ProductInfo(product, "LocalPackage"), 0).OpenView(
        "SELECT `Component`.`ComponentId` FROM `FeatureComponents`, `Component` WHERE `FeatureComponents`.`Component_` = `Component`.`Component` AND `FeatureComponents`.`Feature_` = '" + part + "'");

    asked.Execute();

    return String(asked.Fetch().StringData(1));
}

function whatAShortcutStarts(path) {
    try {
        var shortcut = new ActiveXObject("WScript.Shell").CreateShortcut(path);

        return {
            id: path,
            name: path.split(BACKSLASH).pop().replace(/[.]lnk$/i, ""),
            target: whatAnMsisShortcutStarts(path) || String(shortcut.TargetPath),
            args: String(shortcut.Arguments),
            from: String(shortcut.WorkingDirectory)
        };
    } catch (cannotRead) {
        return { id: path, name: "", target: "", args: "", from: "" };
    }
}

// How the machine is before an installer starts: what is in Windows' list and
// which shortcuts there are, both as {id: true}.
function howThingsAreBeforeAnInstaller() {
    var listed = whatWindowsLists(true), shortcuts = theShortcutsThereAre();
    var was = { listed: {}, shortcuts: {} }, at;

    for (at = 0; at < listed.length; at++) {
        was.listed[listed[at].id] = true;
    }

    for (at = 0; at < shortcuts.length; at++) {
        was.shortcuts[shortcuts[at]] = true;
    }

    return was;
}

// Whether anything has been added since: asked while waiting for a game that
// is not there yet, and far quicker than reading the whole of both.
function anythingIsNewSince(was) {
    var listed = whatWindowsLists(true), shortcuts, at;

    for (at = 0; at < listed.length; at++) {
        if (!was.listed[listed[at].id]) {
            return true;
        }
    }

    shortcuts = theShortcutsThereAre();

    for (at = 0; at < shortcuts.length; at++) {
        if (!was.shortcuts[shortcuts[at]]) {
            return true;
        }
    }

    return false;
}

// Where the game went, off this machine, or null.
function lookForWhereItWent(match, was) {
    var files, shell, paths, starts = [], at;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        shell = new ActiveXObject("WScript.Shell");
        paths = theShortcutsThereAre();

        for (at = 0; at < paths.length; at++) {
            starts.push(whatAShortcutStarts(paths[at]));
        }

        return whereAnotherShopsGameWent(
            match,
            {
                before: was.listed,
                listed: whatWindowsLists(false),
                theRest: theRestOfAnEntry,
                shortcuts: starts,
                hadShortcuts: was.shortcuts,
                windows: String(shell.ExpandEnvironmentStrings("%SystemRoot%"))
            },
            function (path) { return files.FileExists(path); },
            function (folder) {
                var all = [], each;

                if (!files.FolderExists(folder)) {
                    return null;
                }

                for (each = new Enumerator(files.GetFolder(folder).Files); !each.atEnd(); each.moveNext()) {
                    all.push(String(each.item().Name));
                }

                return all;
            });
    } catch (cannotLook) {
        return null;
    }
}

// Writes down where it went, and answers whether it could.
function writeAnotherShopsGameDown(match, went) {
    var at = "HKCU" + BACKSLASH + WHERE_OTHER_GAMES_ARE_WRITTEN + BACKSLASH
        + folderNameFor(match).split(BACKSLASH).join(" ") + BACKSLASH;
    var shell;

    try {
        shell = new ActiveXObject("WScript.Shell");
        shell.RegWrite(at + "gameName", String(match), "REG_SZ");
        shell.RegWrite(at + "path", went.path, "REG_SZ");
        shell.RegWrite(at + "exe", went.exe, "REG_SZ");
        shell.RegWrite(at + "launchParam", went.args, "REG_SZ");
        shell.RegWrite(at + "workingDir", went.from, "REG_SZ");
        shell.RegWrite(at + "listedAs", went.id, "REG_SZ");
        return true;
    } catch (wouldNotWrite) {
        return false;
    }
}

// One value of the entry Windows has for a game written down, or null when
// that entry is gone.
function whatItsEntrySays(registry, id, value) {
    var parts = /^(HK..)\\(.*)$/.exec(String(id || ""));

    return parts
        ? oneStringFrom(registry, parts[1] === "HKCU" ? UNDER_THE_PERSONS_OWN_KEY : 0x80000002, parts[2], value)
        : null;
}

// The games written down that might be this one, each shaped as
// whereTheGameIs shapes GOG's.
//
// One with no program named is there while its folder is, and an uninstaller
// that leaves a save behind leaves the folder. So that one is believed only
// while Windows still lists it.
function theOtherGamesWrittenDown(registry, match) {
    var ids = keysUnder(registry, UNDER_THE_PERSONS_OWN_KEY, WHERE_OTHER_GAMES_ARE_WRITTEN);
    var found = [], which, key, name, exe, id;

    function says(value) {
        return oneStringFrom(registry, UNDER_THE_PERSONS_OWN_KEY, key, value) || "";
    }

    for (which = 0; which < ids.length; which++) {
        key = WHERE_OTHER_GAMES_ARE_WRITTEN + BACKSLASH + ids[which];
        name = says("gameName");

        if (!name || !isTheSameGame(name, match)) {
            continue;
        }

        exe = says("exe");
        id = says("listedAs");

        if (!exe && !whatItsEntrySays(registry, id, "DisplayName")) {
            continue;
        }

        found.push({
            ours: true,
            name: name,
            path: says("path"),
            exe: exe,
            launchParam: says("launchParam"),
            workingDir: says("workingDir"),
            key: key,
            id: id
        });
    }

    return found;
}

// The same as what there is to uninstall, each {name, path, uninstaller, key,
// id}: only while Windows lists it with something to run.
function theOtherGamesToUninstall(registry, match) {
    var written = theOtherGamesWrittenDown(registry, match), found = [], at, command;

    for (at = 0; at < written.length; at++) {
        command = whatItsEntrySays(registry, written[at].id, "UninstallString");

        if (command) {
            found.push({
                name: written[at].name, path: written[at].path, uninstaller: command,
                key: written[at].key, id: written[at].id
            });
        }
    }

    return found;
}

// What is run to uninstall it: what Windows' own list runs, with the program
// in quotes. Its own window opens and asks its own questions. An .msi's
// entry often says /I, which opens a window offering to repair: /X is what
// uninstalls.
function howAnotherShopsGameGoes(command) {
    var it = aCommandInTwo(command);
    var args = /(^|\\)msiexec([.]exe)?$/i.test(it.file) ? it.args.replace(/\/I(?=\s*\{)/i, "/X") : it.args;

    return setQuote(it.file) + (args ? " " + args : "");
}

// Whether one of these programs is an uninstaller still at work. The one that
// was started copies itself to a temporary folder and ends, so that it can
// remove itself, and goes on from there under a name of its kind's: Au_.exe
// or Un_A.exe or Un.exe, _iu14D2N.tmp. Its going says nothing about whether it is done.
function anUninstallerIsAmong(names) {
    var at;

    for (at = 0; at < names.length; at++) {
        if (/^(au_|un|un_[a-z]|unins[0-9]*|uninst|uninstall)[.]exe$|^(_iu|_unins).*[.]tmp$/i.test(String(names[at]))) {
            return true;
        }
    }

    return false;
}

function anUninstallerIsRunning() {
    var names = [], found;

    try {
        found = new Enumerator(wmiFor("cimv2").ExecQuery("SELECT Name FROM Win32_Process"));

        for (; !found.atEnd(); found.moveNext()) {
            names.push(found.item().Name);
        }
    } catch (cannotAsk) {
        return false;
    }

    return anUninstallerIsAmong(names);
}
