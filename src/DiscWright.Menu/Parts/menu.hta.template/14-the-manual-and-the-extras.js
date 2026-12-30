// The manual of the game on screen, or the disc's on a disc of one game,
// opened with whatever reads a PDF on this machine.
function openTheManual() {
    if (aCopyIsReadingTheDisc()) {
        return;
    }

    var game = gameAt(DISC.games, showing);
    var manual = theManualFor(game, DISC);

    // Nothing to open: the button is not on this screen, and a press that
    // reached it anyway must not open the top of the disc in its place.
    if (!manual) {
        return;
    }

    var elsewhere = whyItIsNotOnThisDisc(manual, "The manual of " + game.name, false);

    if (elsewhere) {
        findItOrSay(elsewhere, whichDiscsHold(SET.rows, manual), openTheManual);
        return;
    }

    var wrong = openAManual(onTheDisc(theDisc(), manual));

    if (wrong) {
        alert(wrong);
    }
}

// On a set several games share, a game's own manual and extras are on one
// disc with it and not on every disc, so the button may be pressed with
// another disc in. Then it says which disc, and not that a file is not
// where the menu expected it. Nothing when it is here, when it is the
// disc's own, which rides every disc, or when the set's list does not know
// it: then the button does what it always did.
function whyItIsNotOnThisDisc(path, what, plural) {
    if (!SET || DISC.games.length < 2 || !path || whyNothingRuns()) {
        return null;
    }

    var discs = whichDiscsHold(SET.rows, path);
    var where = onTheDisc(theDisc(), path);

    if (!discs.length || !thereIsNo(where, false) || !thereIsNo(where, true)) {
        return null;
    }

    return itIsOnAnotherDiscSays(what, discs, plural);
}

// The extras of the game on screen, or the disc's, which are a folder rather
// than a thing to run.
function openTheExtras() {
    if (aCopyIsReadingTheDisc()) {
        return;
    }

    var game = gameAt(DISC.games, showing);
    var extras = theExtrasFor(game, DISC);

    if (!extras) {
        return;
    }

    var elsewhere = whyItIsNotOnThisDisc(extras, "The extras of " + game.name, true);

    if (elsewhere) {
        findItOrSay(elsewhere, whichDiscsHold(SET.rows, extras), openTheExtras);
        return;
    }

    var wrong = openTheFolder(onTheDisc(theDisc(), extras));

    if (wrong) {
        alert(wrong);
        return;
    }

    // Two extras of one game can land on two discs. What this disc holds
    // is open, and the line says the rest is on another.
    var discs = SET && DISC.games.length > 1 ? whichDiscsHold(SET.rows, extras) : [];

    if (discs.length > 1 && !theyAreAllAtHome(discs)) {
        sayUnderneath(someOfItIsElsewhereSays("The extras of " + game.name, discs));
    }
}

// The disc's own manual, from the screen that picks a game.
function openTheDiscsManual() {
    // Not under a copy off the same disc, as the rows of a game's screen are
    // not: the small buttons were left live, and opening a manual there held
    // the menu up while the drive did both.
    if (aCopyIsReadingTheDisc()) {
        return;
    }

    var wrong = openAManual(onTheDisc(theDisc(), DISC.manual));

    if (wrong) {
        alert(wrong);
    }
}

// The disc's own extras, from the screen that picks a game.
function openTheDiscsExtras() {
    if (aCopyIsReadingTheDisc()) {
        return;
    }

    var wrong = openTheFolder(onTheDisc(theDisc(), DISC.extras));

    if (wrong) {
        alert(wrong);
    }
}

