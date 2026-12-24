// An installer from another shop: the page's part.
//
// How the machine was is remembered as an installer starts, and once it has
// closed the menu looks at what is new. Everything that decides and every
// word is in menu.js under the same name.
var elsewhere = {
    was: null,          // how things were before the installer: see howThingsAreBeforeAnInstaller
    looking: 0          // which wait for a late one is going on: a new installer ends the one before
};

function anInstallerIsAboutToStart() {
    // Not in a preview, where it is about to be said that nothing starts.
    if (whyNothingRuns()) {
        return;
    }

    elsewhere.was = howThingsAreBeforeAnInstaller();
    elsewhere.looking++;
}

// Looks for a game its installer did not register where GOG's does, and
// writes down where it went. The line to show, or nothing when it was not
// found or was known without looking.
function findWhereItWent(game) {
    var match = game.match || game.name;
    var went;

    if (!elsewhere.was || isInstalled(game)) {
        return "";
    }

    went = lookForWhereItWent(match, elsewhere.was);

    return went && writeAnotherShopsGameDown(match, went) ? whereItWentSays(match, game.name, went) : "";
}

// Some installers hand over to another program and close, and the game comes
// a minute later. So nothing is held and nothing is said, but for ten minutes
// the menu goes on looking, whenever something new has turned up.
function goOnLookingForIt(game) {
    var which = elsewhere.looking;
    var looks = 0;

    function look() {
        var says;

        looks++;

        if (which !== elsewhere.looking || looks > 120) {
            return;
        }

        if (!restoring.busy && !uninstalling.running && addOnRunning === null && anythingIsNewSince(elsewhere.was)) {
            says = findWhereItWent(game);

            if (says) {
                theInstallersGameIsThere(game, says);
                return;
            }
        }

        window.setTimeout(look, 5000);
    }

    window.setTimeout(look, 5000);
}

// Found late: the big button says Play, when the game is still on screen.
function theInstallersGameIsThere(game, says) {
    var now = gameAt(DISC.games, showing);

    if (now === game) {
        if (SET) {
            showTheSet(game);
        } else {
            sayOnTheBigButton(whatTheBigButtonSays(game));
        }

        showAddOnsOf(game);
    }

    sayUnderneath(says);
    fitTheAddOns();
}

// Another shop's uninstaller ends at once and goes on under another name, so
// the wait is for that one too, and for a moment before it has begun.
function anotherShopsUninstallerIsStillAtIt(how, looks) {
    return how.kind === "another" && aCopyIsStillThere(how) && (looks < 4 || anUninstallerIsRunning());
}
