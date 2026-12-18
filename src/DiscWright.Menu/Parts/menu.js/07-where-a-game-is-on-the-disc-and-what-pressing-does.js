// Where the disc is, worked out from the menu's own address.
//
// AutoRun can start a disc file with no drive letter, so a relative path is no
// use and this has to come from the URL. The menu lives in AUTORUN, so the
// disc itself is one folder above it.
//
// A file URL arrives with leading slashes that are not part of the path,
// except on a network share, where two of them are. Learned in v1's launcher
// and worth having in one place: the launcher at the top of the disc solves
// the same problem for itself.
function theDiscIsAbove(menuUrl) {
    var cleaned = String(menuUrl || "").replace(/^file:/i, "").split("/").join(BACKSLASH);
    var leading = 0;
    var rest, cut;

    try {
        cleaned = decodeURIComponent(cleaned);
    } catch (notEncoded) {
    }

    while (cleaned.charAt(leading) === BACKSLASH) {
        leading++;
    }

    if (leading) {
        rest = cleaned.substring(leading);

        if (/^[A-Za-z]:/.test(rest)) {
            cleaned = rest;
        } else if (leading >= 3) {
            cleaned = BACKSLASH + BACKSLASH + rest;
        }
    }

    // Up twice: out of the file, then out of AUTORUN.
    for (cut = 0; cut < 2; cut++) {
        var at = cleaned.lastIndexOf(BACKSLASH);

        if (at <= 0) {
            return cleaned;
        }

        cleaned = cleaned.substring(0, at);
    }

    // A disc at the top of its drive is "D:\", never "D:". To Windows, "D:"
    // means whichever folder is current on D, so a set copied robocopy "D:"
    // from D:\AUTORUN when somebody had opened the disc in Explorer and
    // double-clicked menu.hta there, and said its files "would not copy" and
    // the disc "may be scratched". The check and Copy and play read the same
    // root. AutoPlay starts the menu from the top of the disc, which is why
    // every disc burned so far installed. Found on the VM on 2026-11-12.
    if (/^[A-Za-z]:$/.test(cleaned)) {
        cleaned += BACKSLASH;
    }

    return cleaned;
}

// A path on the disc, out of the one the builder wrote into the facts.
//
// Those are written with forward slashes, because they go into a script rather
// than into a Windows API, and they are relative to the root of the disc
// because a disc does not know which letter it will be given.
function onTheDisc(discFolder, relative) {
    var parts, at, path;

    if (!relative) {
        return "";
    }

    parts = String(relative).split("/");
    path = String(discFolder || "");

    for (at = 0; at < parts.length; at++) {
        if (parts[at] === "") {
            continue;
        }

        if (path.length > 0 && path.charAt(path.length - 1) !== BACKSLASH) {
            path += BACKSLASH;
        }

        path += parts[at];
    }

    return path;
}

// What pressing the one big button should actually do.
//
// A game's own folder on the disc.
//
// THE EMPTY ONE IS THE ORDINARY ONE. A game that is the only thing on a disc
// sits at the root, beside the menu and the autorun, and its folder is the
// empty string. onTheDisc answers an empty relative with an empty path, which
// is right for a file that is not there and wrong for the root itself: the
// copy was handed nothing, walked nothing, found nothing, and said "There is
// nothing in that folder to copy" about a disc with the game sitting on it.
//
// So no folder means the disc. Found on a real disc on 2026-11-05, by case 7.
function theGamesFolder(discFolder, folder) {
    return folder && String(folder).length > 0
        ? onTheDisc(discFolder, folder)
        : String(discFolder || "");
}

// Three different acts wearing one button, and which it is was already decided
// by whatToDoWith: this says where the thing to do it to actually lives. Kept
// apart from the doing so that it can be checked without running anything.
function whatPressingItDoes(game, where, discFolder) {
    if (!game) {
        return null;
    }

    // Already on the machine. Play what is installed, from where it is
    // installed, and do not offer to install over the top of a save game.
    if (where) {
        // A folder of files nobody picked a program out of: installed, and
        // its folder is what there is to open.
        if (!where.exe) {
            return { act: "open", run: where.dir, from: "" };
        }

        return { act: "play", run: where.exe, from: where.from || where.dir, args: where.args || "" };
    }

    if (game.runs && String(game.runs).length > 0) {
        return {
            act: "install",
            run: onTheDisc(discFolder, game.runs),
            from: theGamesFolder(discFolder, game.folder)
        };
    }

    // Nothing on the disc to install it, so the menu installs it: copied
    // off the disc to where the page says. A game run from the disc cannot
    // save: the disc is read only, and the first time it tries to write a
    // save it either fails or silently writes nowhere.
    return { act: "copy", run: theGamesFolder(discFolder, game.folder), from: "" };
}

// What an add-on's button runs, or nothing when it must not be pressed yet.
//
// Asked here as well as drawn dead in the page, because a dead button somebody
// clicks anyway is still a click, and a patch run before its game half-applies
// to nothing and leaves no sign that it did.
function whatAnAddOnRuns(addOn, gameIsInstalled, discFolder) {
    if (!addOn || !canRunAddOnYet(gameIsInstalled)) {
        return null;
    }

    return onTheDisc(discFolder, addOn.runs);
}

