// What to run once a game has been copied, or nothing.
//
// Only when the disc knows exactly one thing to run. Several candidates is a
// question nobody has answered yet, and guessing which of six executables
// starts a game is how somebody ends up running an uninstaller.
function whatToRunAfterCopying(game, destination) {
    if (!game || !game.plays || String(game.plays).length === 0) {
        return null;
    }

    return onTheDisc(destination, game.plays);
}

// Everything that has to be copied, as a flat list with sizes.
//
// Gathered before anything is copied, because the bar needs to know the whole
// before it can say how far along it is, and because a folder that cannot be
// read is better found now than half way through.
function whatThereIsToCopy(files, from, notTheGame) {
    var found = [];

    // A game that is the only thing on a disc sits at the root, beside the
    // menu, the autorun and the checksums. Copying it should not carry those
    // onto somebody's hard disk.
    function oursRatherThanTheirs(name) {
        var at;

        if (!notTheGame) {
            return false;
        }

        for (at = 0; at < notTheGame.length; at++) {
            if (String(name).toLowerCase() === String(notTheGame[at]).toLowerCase()) {
                return true;
            }
        }

        return false;
    }

    function walk(folder, under) {
        var subs, items;

        try {
            items = new Enumerator(folder.Files);
        } catch (cannotRead) {
            return;
        }

        for (; !items.atEnd(); items.moveNext()) {
            if (under.length === 0 && oursRatherThanTheirs(items.item().Name)) {
                continue;
            }

            found.push({
                from: items.item().Path,
                to: under.length > 0 ? under + BACKSLASH + items.item().Name : items.item().Name,
                bytes: items.item().Size
            });
        }

        subs = new Enumerator(folder.SubFolders);

        for (; !subs.atEnd(); subs.moveNext()) {
            if (under.length === 0 && oursRatherThanTheirs(subs.item().Name)) {
                continue;
            }

            walk(subs.item(), under.length > 0 ? under + BACKSLASH + subs.item().Name : subs.item().Name);
        }
    }

    try {
        walk(files.GetFolder(from), "");
    } catch (noSuchFolder) {
        return [];
    }

    return found;
}

// The sum of a list from whatThereIsToCopy.
function howMuchInAll(items) {
    var total = 0;

    for (var at = 0; at < items.length; at++) {
        total += items[at].bytes;
    }

    return total;
}

// Whether a copy finished with everything the same size it started.
//
// Not a hash: a disc menu has no business reading several gigabytes twice, and
// the thing this catches is the copy that stopped half way, which is what
// happens when somebody takes the disc out.
function everythingArrived(files, items, destination) {
    for (var at = 0; at < items.length; at++) {
        var landed = onTheDisc(destination, items[at].to.split(BACKSLASH).join("/"));

        try {
            if (!files.FileExists(landed) || files.GetFile(landed).Size !== items[at].bytes) {
                return items[at].to;
            }
        } catch (cannotTell) {
            return items[at].to;
        }
    }

    return null;
}

