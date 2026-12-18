
// ===========================================================================
// A folder of game files on a set, installed like a game.
//
// A folder of game files too big for one disc was the last place the menu
// still talked about an installer that was not there. Its page said "Its
// installer is copied off them and put back together" under a button saying
// "Copy and install", promised that "its own installer asks where to install
// the game", copied the game into a folder named "<game> installer", started
// it from there, and wrote nothing down: the next time the disc went in it
// said Install again. The owner, on 17 December 2026: just the bar and what
// somebody needs to set, the way games on discs were.
//
// So it is asked about once, where the game goes, in the sentences every
// other install's page uses. The discs are copied straight into that
// folder, and when every file is there the game is written down as a folder
// of files on one disc is, so the button says Play.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Whether the game on a set is installed this way: a folder of files, and
// not while an add-on is being fetched off the discs.
function aSetsGameIsAFolderOfFiles(game, fetchingAnAddOn) {
    return !fetchingAnAddOn && isAFolderOfFiles(game);
}

// Whether a game is on this machine with nothing picked to start it, so
// that its folder is what there is to open. Asked by a set's button, which
// says Play of anything installed.
function aGameOnTheMachineOnlyOpens(game) {
    return whatTheBigButtonSays(game) === "Open";
}

// The page before a folder of files on a set is installed: how it comes,
// where it goes and whether it fits. The same shape every install's page
// hands back.
//
// bytes is what copying it off the discs still takes, free is -1 when it
// cannot be told, whyNot is whyAGameCannotGoThere's answer, scan is
// setScan's for that folder, discs how many the set has and onDiscs which
// of them this game is on, given on a set several games share.
//
// No line about a licence: there is no installer here whose licence a quiet
// install would have stepped over.
function aSetsFolderPageSays(name, folder, bytes, free, whyNot, scan, discs, onDiscs) {
    var game = String(name || "This game");
    var short = !whyNot && free >= 0 && bytes > 0 && free < bytes;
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

    says += (scan && scan.complete ? " It is in " : " It goes in ") + folder + ".";

    if (whyNot) {
        says += " " + whyNot + " Change folder picks another place.";
    } else if (short) {
        says += " That drive has " + bytesInWords(free) + " free and the game needs " + bytesInWords(bytes)
            + ". Change folder picks another place.";
    } else if (bytes > 0) {
        says += " It needs " + bytesInWords(bytes)
            + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    }

    return { headline: "Install", says: says, go: "Install", note: "", short: !!whyNot || short };
}
