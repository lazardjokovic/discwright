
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
function whatAQuietPatchLeft(changed, code, read) {
    if (changed) {
        return "applied";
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

// What is said while a patch runs, as the bar and the line under it. at is
// which patch of how many, counted from nought.
//
// The bar has no figure. A patch reads the game it changes and not itself:
// measured, 355 MB for a patch of 4 MB, so nothing on the disc says how far
// it is.
function whatAQuietUpdateSays(name, at, of, workers, read) {
    if (workers === 0 && read < 1048576) {
        return { bar: 0, says: "Starting the update." };
    }

    if (workers < 2 && read < QUIET_BEGUN_AT) {
        return { bar: 0, says: "Windows asks whether the update may make changes. Updating starts when you say Yes." };
    }

    return { bar: -1, says: "Updating " + name + "." + (of > 1 ? " Update " + (at + 1) + " of " + of + "." : "") };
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
                + (last === "broke" ? "The last update stopped part way." : "The last update did not start.")
                + " Its button tries again."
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
// nothing when it says none.
function theVersionInstalledOf(games, match) {
    var i;

    for (i = 0; i < games.length; i++) {
        if (games[i].name.length > 0 && games[i].version.length > 0 && isTheSameGame(games[i].name, match)) {
            return games[i].version;
        }
    }

    return "";
}
