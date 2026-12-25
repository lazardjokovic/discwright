// The installed copy to play, chosen from what GOG registered, or null.
//
// Each entry is one game's registry values: { name, path, exe, exeFile,
// launchParam, workingDir }. Kept apart from the reading of the registry, so
// that cscript can check the choosing without a registry to read.
//
// The same name beats one inside another: with Duke Nukem and Duke Nukem 3D
// Atomic Edition both installed, a disc's "Duke Nukem" is the first. And an
// entry is believed only when its program is really there, because an entry
// left behind by an uninstall that did not finish is the common case.
//
// GOG's own arguments and working folder go with it. For a DOS game the
// program is DOSBox, which needs -conf "..\dosbox_game.conf" and the DOSBOX
// folder to start in: run bare, from the game's folder, it stopped at Z:\>
// and did nothing, xniwo's Duke Nukem 2, discwright#98, 30 November 2026.
//
// folderIsThere is asked only of what the menu wrote down itself about a
// folder of files with no program picked out of it: installed while its
// folder is there, with nothing to run and the folder to open.
function theInstalledCopyOf(entries, match, exists, folderOf, joined, folderIsThere) {
    var best = null, bestSure = 0, at, entry, sure, exe;

    for (at = 0; at < entries.length; at++) {
        entry = entries[at];
        sure = entry && entry.name ? howSureTheSameGame(entry.name, match) : 0;

        if (sure <= bestSure) {
            continue;
        }

        exe = entry.exe && exists(entry.exe) ? entry.exe
            : entry.path && entry.exeFile && exists(joined(entry.path, entry.exeFile)) ? joined(entry.path, entry.exeFile)
            : null;

        if (!exe) {
            // Half a step less sure than it is, so that a copy as sure that
            // can be played is the one found, whichever was read first.
            if (entry.ours && !entry.exe && entry.path && folderIsThere && folderIsThere(entry.path)
                    && sure - 0.5 > bestSure) {
                best = { exe: "", dir: entry.path, from: entry.path, args: "" };

                if (entry.ofFiles) {
                    best.ofFiles = true;
                }

                bestSure = sure - 0.5;
            }

            continue;
        }

        best = {
            exe: exe,
            dir: entry.path || folderOf(exe),
            from: entry.workingDir || entry.path || folderOf(exe),
            args: entry.launchParam ? String(entry.launchParam).replace(/^\s+|\s+$/g, "") : ""
        };

        // Said only of a folder of files the menu put there itself, which is
        // the only kind it writes in again: see "A patch made of files".
        if (entry.ofFiles) {
            best.ofFiles = true;
        }

        bestSure = sure;
    }

    return best;
}

// A way into WMI that exists in the engine this menu actually runs in.
//
// NOT GetObject, AND THE REASON IS THE DOCUMENT MODE. menu.hta asks for
// IE=9, because mode 9 is the only one with rgba that still applies the
// disc's icon. GetObject is a JScript 5 host global and the mode 9 engine
// does not expose it: every call throws ReferenceError, 'GetObject' is
// undefined. ActiveXObject survives, which is what hid this, because the
// FileSystemObject a line below kept working.
//
// What that cost: whereTheGameIs threw on its first line every time and
// returned null, so no game was ever seen as installed, so the big button
// always said Install and every add-on stayed dead for ever. Found on a
// real disc on 2026-11-04, with Hollow Knight installed and registered
// and the menu still refusing to believe it.
function wmiFor(area) {
    return new ActiveXObject("WbemScripting.SWbemLocator")
        .ConnectServer(".", "root" + BACKSLASH + area);
}

// Where an installed copy of this game is, or null.
//
// Read through WMI rather than with WScript.Shell, because the games are under
// a key named by a number nobody knows in advance, and only WMI can list the
// keys under a key. Both views are looked in: a 32 bit game on a 64 bit Windows
// registers under WOW6432Node and a 64 bit one does not.
//
// The folder matters as much as the executable. It is where GOG's own
// goggame-<id>.info sits, and that file is the only place a bundle admits to
// holding more than one game.
function whereTheGameIs(match) {
    var UNDER_LOCAL_MACHINE = 0x80000002;
    var bases = ["SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "Games",
                 "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "Games"];
    var files, registry, at, ids, which, key, name, entries = [];

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        registry = wmiFor("default").Get("StdRegProv");
    } catch (noRegistry) {
        // No WMI, or no permission to ask it. Not knowing is not the same as
        // knowing it is absent, but the menu has only one honest move either
        // way: leave the add-ons alone.
        return null;
    }

    for (at = 0; at < bases.length; at++) {
        ids = keysUnder(registry, UNDER_LOCAL_MACHINE, bases[at]);

        for (which = 0; which < ids.length; which++) {
            key = bases[at] + BACKSLASH + ids[which];
            name = oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "gameName");

            // Only the ones that might be this game are read any further.
            if (!name || !isTheSameGame(name, match)) {
                continue;
            }

            // The value names in any case: GOG writes "launchParam" for one
            // game and "LAUNCHPARAM" for another, and the registry does not
            // care which.
            entries.push({
                name: name,
                path: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "path"),
                exe: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "exe"),
                exeFile: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "exeFile"),
                launchParam: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "launchParam"),
                workingDir: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "workingDir")
            });
        }
    }

    // After GOG's, so that a game GOG registered is the one played when
    // both are there: the folders of files the menu installed itself.
    // And the ones another shop's installer put there, found once it closed.
    entries = entries.concat(theFolderGamesWrittenDown(registry, match), theOtherGamesWrittenDown(registry, match));

    return theInstalledCopyOf(
        entries,
        match,
        function (path) { return files.FileExists(path); },
        function (path) { return files.GetParentFolderName(path); },
        function (folder, file) { return files.BuildPath(folder, file); },
        function (folder) { return files.FolderExists(folder); });
}

// The names of the keys under one key, or an empty list.
function keysUnder(registry, where, key) {
    var asking, answer;

    try {
        asking = registry.Methods_.Item("EnumKey").InParameters.SpawnInstance_();
        asking.hDefKey = where;
        asking.sSubKeyName = key;
        answer = registry.ExecMethod_("EnumKey", asking);

        if (answer.ReturnValue !== 0 || answer.sNames === null) {
            return [];
        }

        return new VBArray(answer.sNames).toArray();
    } catch (nothingThere) {
        return [];
    }
}

// One string value, or null.
function oneStringFrom(registry, where, key, value) {
    var asking, answer;

    try {
        asking = registry.Methods_.Item("GetStringValue").InParameters.SpawnInstance_();
        asking.hDefKey = where;
        asking.sSubKeyName = key;
        asking.sValueName = value;
        answer = registry.ExecMethod_("GetStringValue", asking);

        if (answer.ReturnValue === 0) {
            return answer.sValue;
        }
    } catch (nothingThere) {
    }

    return null;
}

