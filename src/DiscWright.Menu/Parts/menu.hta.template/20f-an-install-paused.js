// An install paused, and carried on: the page's part.
//
// Everything that decides and every word is in menu.js under "An install
// paused, and carried on". What is here asks the page's own state and draws
// the small button.

// Whether the set on screen was paused by hand and waits to be carried on.
function aSetIsPaused() {
    var game;

    // Asked of the registry only when everything else says so: this is
    // looked at twice a second while a disc is read.
    if (!SET || !asOne.on || !restoring.stopped || restoring.busy) {
        return false;
    }

    game = gameAt(DISC.games, showing);

    return aSetIsPausedAsOne(asOne.on, asOne.game === game, restoring.stopped, restoring.busy, isInstalled(game));
}

// The small button under the bar says what pressing it does to this copy.
// Paused, it is still the install's button, greyed, and says Pause.
function theStopButtonFollows(paused) {
    document.getElementById("stopTheCopy").innerText = whatStoppingACopyIsCalled(aSetIsBusyAsOne() || paused === true, restoring.stopping);
}
