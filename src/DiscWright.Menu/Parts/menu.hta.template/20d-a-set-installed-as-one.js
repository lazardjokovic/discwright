// A game on several discs, installed as one thing: the page's part.
//
// One bar from the first disc to the end of the install, one word on the
// button, and the copy removed by itself afterwards. Everything that decides
// and every word is in menu.js under "A game on several discs, installed as
// one thing". What is here keeps count and draws.
var asOne = {
    on: false,          // a set is being installed this way
    game: null,         // which game
    installer: false,   // whether an installer runs after the discs
    all: 0,             // bytes the discs hold of it
    before: 0,          // bytes read off the discs before the one in the drive
    counted: false,     // whether the disc that finished has been counted
    percent: 0,         // how far the bar has been drawn
    looks: []           // how far the disc in the drive was at each look
};

// A set goes to work this way, or carries on.
function aSetGoesAsOne(game, hasAnInstaller) {
    if (!(asOne.on && asOne.game === game)) {
        asOne.percent = 0;
        asOne.before = 0;
        asOne.all = 0;
    }

    asOne.on = true;
    asOne.game = game;
    asOne.installer = !!hasAnInstaller;
}

function aSetIsDoneAsOne() {
    asOne.on = false;
    asOne.game = null;
}

// Whether the game on screen is one that installs this way at all.
function aSetsGameGoesAsOne() {
    return !!SET && !restoring.what && (aSetIsInstalledQuietly() || aSetsFolderIsInstalled());
}

// Whether the set at work on screen is at work this way.
function aSetIsBusyAsOne() {
    return asOne.on && !!SET && restoring.busy && !restoring.what && asOne.game === gameAt(DISC.games, showing);
}

// What has come off the discs so far, counted from the folder. Before a
// disc is read, what is here from that disc is left to the copy to count.
function countTheSetAsOne(discAboutToBeRead) {
    var mine = theGathering();
    var is = howMuchOfASetIsHere(
        mine.rows, mine.joins, sizeOfUnder(new ActiveXObject("Scripting.FileSystemObject"), theRestoreFolder()),
        discAboutToBeRead);

    asOne.all = is.all;
    asOne.before = is.read;
}

// A disc begins: what the discs before it brought is counted once, from the
// folder, so a set carried on with another day starts where it stood.
function aSetsDiscBeginsAsOne() {
    if (!asOne.on) {
        return;
    }

    countTheSetAsOne(SET.discIn);
    asOne.counted = false;

    // A disc has a speed of its own, and the wait for it is not reading.
    asOne.looks = [];
}

// The line while the discs are read, and the bar's figure kept with it.
function theSetsLineAsOne() {
    var read = typeof restoring.read === "number" && restoring.read > 0 ? restoring.read : 0;
    var timeLeft = "";

    if (typeof restoring.bytes === "number" && read > restoring.bytes) {
        read = restoring.bytes;
    }

    if (restoring.copying) {
        asOne.percent = howFarASetIs(
            asOne.before + (restoring.done || 0) + read, asOne.all, false, 0, asOne.installer, asOne.percent);
        aDiscIsLookedAt(
            asOne.looks, (new Date()).getTime(), typeof restoring.read === "number" ? (restoring.done || 0) + read : -1);
        timeLeft = howLongADiscHasLeft(asOne.looks, restoring.all);
    } else if (!asOne.counted) {
        // A disc has finished: counted once from the folder, and exactly.
        asOne.counted = true;
        countTheSetAsOne();
        asOne.percent = howFarASetIs(asOne.before, asOne.all, false, 0, asOne.installer, asOne.percent);
    }

    return whatASetSaysAsOne(asOne.game.name, asOne.percent, restoring.wanting, timeLeft, restoring.anotherSets);
}

// What a quiet install draws, seen as the end of the one bar.
function aSetsQuietInstallAsOne(now) {
    if (!asOne.on || !SET || quietly.game !== asOne.game) {
        return now;
    }

    asOne.percent = howFarASetIs(0, 0, true, now.bar, true, asOne.percent);

    return {
        bar: asOne.percent,
        says: whatASetsQuietInstallSays(quietly.game.name, now, asOne.percent, quietly.timeLeft)
    };
}

// After a quiet install on a set: the copy the installer was put together
// in is removed by itself when the game is installed, and offered on its
// button when it is not removed, as it always was.
function theSetsCopyAfterAQuietInstall(game, installed) {
    var dir = "";
    var wrong = "could not look";

    try {
        dir = whereItIs() === "gathered" ? theShare().dir : "";

        if (aSetsCopyIsRemovedByItself(installed, theShare().goes, dir && theCopyMayGo(game, dir))) {
            wrong = removeTheCopy(new ActiveXObject("Scripting.FileSystemObject"), dir);
        }
    } catch (cannotRemove) {
        wrong = "could not remove";
    }

    if (wrong) {
        offerTheCopyThatIsThere(game);
    }
}
