// Which screen the menu opens on.
//
// One game and it opens on that game, because a chooser offering one choice is
// a door with one door behind it. Several and it opens on the chooser, because
// picking is the first thing somebody has to do.
function whichScreenToOpenOn(games) {
    if (!games || games.length <= 1) {
        return "game";
    }
    return "chooser";
}

// One game out of the list, or nothing.
//
// Bounds checked, because the index comes from whatever the menu was told, and
// an index past the end in JScript is not an error: it is undefined, and the
// next line asks undefined for its name and the whole menu stops.
function gameAt(games, index) {
    if (!games || index < 0 || index >= games.length) {
        return null;
    }
    return games[index];
}

// What the one coloured button on a game's screen says.
//
// installed is true, false, or "opens" for a game that is on the machine
// with nothing to start it.
//
// Every game is installed, and played once it is. A game with an installer
// is installed by it. A game that is a folder of files is put on the machine
// by the menu, because a game run off a disc cannot save: the disc is read
// only, and the first time it tries to write a save it either fails or
// silently writes nowhere. That said "Copy and play" until the owner asked,
// on 17 December 2026, for what a game on a disc always said.
function whatToDoWith(game, installed) {
    if (!game) {
        return "";
    }

    // Already on the machine, so the thing somebody came to do is play it.
    // Offering to install it again over the top is how a save game dies.
    if (installed === true) {
        return "Play";
    }

    // On the machine, AND NOTHING WAS PICKED TO START IT, so nothing is
    // going to be started, and the button does not promise a game it is
    // never going to run: a disc did once, seen on a real one, 2026-11-05,
    // case 7 part 3. Its folder is what there is to open. Said by what is
    // on the machine and not by what the disc knows, because the copy there
    // is not always this disc's: see whatTheBigButtonSays.
    if (installed === "opens") {
        return "Open";
    }

    return "Install";
}

