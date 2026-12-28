
// ===========================================================================
// A game found by the folder it went in.
//
// After a quiet install the menu asks GOG's part of the registry for the
// game by its name, and two real ones were not found there on 28 December
// 2026. Stronghold Crusader HD is registered as Stronghold Crusader Extreme
// HD, and an older Stronghold Crusader is not registered there at all. Both
// were on the machine and played, and the menu said "cannot find it among
// the games on this PC" and went on offering Install.
//
// The menu chose the folder, so it can ask the other way round: what does
// Windows list as being in it? That entry is then read as another shop's is,
// and written down the same way, so the disc says Play from now on.

// Whether an entry of Windows' list may be a GOG installer's: they are all
// made with one tool, which ends the name of its entry like this. Asked
// first, because reading where every program on a machine is takes seconds.
function isAnEntryOfGogsKind(id) {
    return /_is1$/i.test(String(id || ""));
}

// How the machine would have been before, if the only new thing were what is
// in this folder. Null when nothing listed is in it. rest reads the
// remainder of an entry.
function asBeforeWhatIsInAFolder(folder, listed, rest) {
    var was = { listed: {}, shortcuts: {} }, found = false, at;

    for (at = 0; at < listed.length; at++) {
        if (isAnEntryOfGogsKind(listed[at].id) && isTheSameFolder(rest(listed[at]).folder, folder)) {
            found = true;
        } else {
            was.listed[listed[at].id] = true;
        }
    }

    return found ? was : null;
}

function isTheSameFolder(one, other) {
    function plain(folder) {
        return withoutTheLastSlash(String(folder || "").replace(/^\s*"|"\s*$/g, "")).toLowerCase();
    }

    return plain(one).length > 0 && plain(one) === plain(other);
}

// Looks for a game in the folder the menu told its installer to use, and
// writes down where it is. True when the menu knows it from now on.
function aGameIsFoundByItsFolder(game, folder) {
    var match = game.match || game.name, was, went;

    try {
        was = asBeforeWhatIsInAFolder(folder, whatWindowsLists(true), theRestOfAnEntry);
    } catch (cannotLook) {
        return false;
    }

    went = was ? lookForWhereItWent(match, was) : null;

    return !!went && !!went.exe && isTheSameFolder(went.path, folder)
        && writeAnotherShopsGameDown(match, went) && isInstalled(game);
}
