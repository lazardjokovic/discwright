
// ===========================================================================
// A set installed quietly.
//
// A game spread over several discs asked two questions about where. The
// menu's page asked where its installer was to be put back together, under
// a button saying "Copy and install", and then GOG's own installer opened
// and asked where the game went. The owner, on 17 December 2026: just the
// bar and what somebody needs to set, "no confusing text, copy and install
// etc", the way games on discs were.
//
// So a game the disc says can be installed quietly is asked about once,
// before anything is copied: where the game goes. Its installer is put back
// together beside that folder, the discs are asked for as they always were,
// and then the game is installed with the bar and no window of GOG's. What
// was copied off the discs is offered for removal afterwards, as before.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Whether the game on a set is installed this way. Not while it is an
// add-on that is being fetched off the discs, which has a page of its own,
// and not one from another shop.
function aSetsGameInstallsQuietly(game, fetchingAnAddOn) {
    return !fetchingAnAddOn && installsQuietly(game) && !isFromAnotherShop(game);
}

// Where a set's installer is put back together when the game goes in
// gameFolder: beside it, in the same folder of games, under the name the
// menu gives such a folder. So one answer settles both, and what is copied
// lands on the drive somebody picked and not on another.
function whereASetsCopyGoesBeside(gameFolder, name) {
    var folder = withoutTheLastSlash(gameFolder);
    var cut = folder.lastIndexOf(BACKSLASH);
    var parent = cut > 0 ? folder.slice(0, cut) : folder;

    return parent + BACKSLASH + installerFolderName(name);
}

// Which of two folders a set's installer is put back together in: beside
// the game, unless some of it is already copied to where it was going
// before and none beside the game. Nothing already copied off a disc is
// copied a second time for the sake of where it sits.
//
// copiedBeside and copiedBefore are how many of its files are whole in each.
function whereASetsCopyStays(beside, before, copiedBeside, copiedBefore) {
    return copiedBeside > 0 || !(copiedBefore > 0) ? beside : before;
}

// The page before a set is installed quietly: where the game goes and
// whether it fits. The same shape aQuietInstallPageSays hands back.
//
// copyBytes is what putting the installer back together still takes on the
// game's drive, nothing when that is done or is on another drive. gameBytes
// is what the game takes installed when the disc knows (known), and else
// the size of its installer, which is the least it can be. free is -1 when
// it cannot be told, whyNot is whyAGameCannotGoThere's answer, scan is
// setScan's for the folder the installer is put together in, discs how many
// the set has and onDiscs which of them this game is on, given on a set
// several games share.
function aQuietSetsPageSays(name, folder, copyBytes, gameBytes, known, free, whyNot, scan, discs, onDiscs) {
    var game = String(name || "This game");
    var need = (copyBytes > 0 ? copyBytes : 0) + (gameBytes > 0 ? gameBytes : 0);
    var short = !whyNot && free >= 0 && need > 0 && free < need;
    var needs = (known ? "" : "at least ") + bytesInWords(need) + " while it installs";
    var says;

    if (scan && scan.complete) {
        says = "It is already copied off the discs.";
    } else if (scan && scan.ok > 0) {
        says = "Part of it is already copied off the discs.";
    } else {
        says = onDiscs && onDiscs.length
            ? game + " is on " + discsInWords(onDiscs) + " of this set."
            : game + " comes on " + discs + " discs.";
    }

    says += " It goes in " + folder + ".";

    if (whyNot) {
        says += " " + whyNot + " Change folder picks another place.";
    } else if (short) {
        says += " That drive has " + bytesInWords(free) + " free and it needs " + needs
            + ". Change folder picks another place.";
    } else if (need > 0) {
        says += " It needs " + needs + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    }

    return {
        headline: "Install",
        says: says,
        go: "Install",
        note: whyNot || short ? "" : "Installing accepts the game's licence, EULA.txt in its folder.",
        short: !!whyNot || short
    };
}

// What is still to be copied off the discs before the installer is whole,
// in bytes: all the set needs while it works, less what is whole already.
function whatASetStillCopies(rows, joins, scan) {
    var left;

    if (!scan || scan.complete) {
        return 0;
    }

    left = Math.ceil(setBytesNeeded(rows, joins) - scan.bytes * (scan.ok / Math.max(1, scan.total)));

    return left > 0 ? left : 0;
}

// Whether two folders are on one drive, by the letter each begins with.
function onOneDrive(one, other) {
    return String(one).slice(0, 2).toLowerCase() === String(other).slice(0, 2).toLowerCase();
}
