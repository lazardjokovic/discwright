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

// What to do once a game has finished copying.
//
// THE DECISION IS HERE AND THE PAGE ONLY ACTS ON IT. All of this used to be
// written out in the page, where no test could reach it, and the cost showed
// the first time it was judged: part 3 of case 7 says the menu copies the
// folder and opens it, and after the press there was nothing left to look at.
// The copy was there and nothing had started, which is two thirds of an
// answer, and whether Explorer ever opened could not be established at all.
// A decision that can be asked the question directly can be judged.
//
// Returns {act, what, say}. act is "stop" when the copy is not whole, "run"
// when the disc knows what starts the game, and "open" when it does not, which
// is the ordinary answer for a folder nobody picked a launcher out of. say is
// a warning to show first, or nothing.
function whatToDoAfterACopy(game, where, bad, stuck, missing) {
    var plays;

    // Not whole, so nothing is started on top of it. A half copied game that
    // runs is worse than one that does not: it fails somewhere later and
    // nobody connects it to the disc.
    if (bad > 0 || missing) {
        return {
            act: "stop",
            what: where,
            say: (missing
                ? "Some of it did not arrive, starting with " + missing + "."
                : bad + " of the files would not copy.")
                + "\n\nIt is in " + where + "."
        };
    }

    plays = whatToRunAfterCopying(game, where);

    return {
        act: plays ? "run" : "open",
        what: plays || where,

        // Said rather than swallowed. A game whose files are still read-only
        // runs and then cannot save, and that is a fault nobody would connect
        // to a disc they copied an hour earlier.
        say: stuck > 0
            ? stuck + " of the copied files are still read-only, so the game may not be able to save."
                + "\n\nRight click the folder, Properties, and clear Read-only: " + where
            : null
    };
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

