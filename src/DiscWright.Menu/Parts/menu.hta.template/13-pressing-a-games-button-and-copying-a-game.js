// The one big button.
//
// The starting itself is in menu.js, where cscript can run it against a real
// executable. An HTA is invisible to UI Automation, so nothing can press a
// button in this page: whatever lives here can never be tested.
function doTheThing() {
    var game = gameAt(DISC.games, showing);
    var where = whereTheGameIs(game ? (game.match || game.name) : "");
    var doing = whatPressingItDoes(game, where, theDisc());
    var wrong;

    // A disc of a set cannot install on its own. The game is put back
    // together from every disc first, and installed from there. Unless it
    // is already on the machine, in which case the button says Play and
    // does that.
    // Already at it. The button is drawn dead while a set copies, joins or
    // waits for the next disc, and a press on it does nothing rather than
    // starting a second copy over the first.
    //
    // On any disc, not only a set's: with one game installing, Back and then
    // another game's grey Install started a second installer on top of it.
    if (restoring.busy || aPersonPressedMeanwhile()) {
        return;
    }

    // Nor while the disc is being checked: two readers on one disc slow
    // each other down and either can be the one that reads it wrong.
    if (checking) {
        return;
    }

    if (SET && !where) {
        // Where its share of the set is decides it. Spread over discs, it
        // is copied off them first. Whole on another disc, that disc is
        // asked for. Whole on this one, it is a game on a disc, and the
        // rest of this is what a disc that stands alone does.
        var sits = whereItIs();

        if (sits === "gathered") {
            restoreGo();
            return;
        }

        if (sits === "elsewhere") {
            askForItsDisc();
            return;
        }

        // Here, as far as this page knows, and what it knows may be a disc
        // ago: the menu stays open while discs are swapped by hand. Asked
        // of the drive, then, and when the game is not on what is in it,
        // its disc is asked for like any other. Not asked again once that
        // disc has come in: a file that is missing from its own disc is
        // said to be missing, and not waited for for ever.
        if (sits === "here" && !restoring.itsDiscCameIn && !itIsOnTheDiscInTheDrive(game)) {
            askForItsDisc();
            return;
        }
    }

    if (!doing) {
        sayWhatIsWrong("There is nothing on this disc for that button to start.");
        return;
    }

    // A folder of files is installed by the menu, and the page asks where
    // it goes first.
    if (doing.act === "copy") {
        askWhereAFolderGoes(game, doing.run);
        return;
    }

    // Installed, with no program picked out of it: its folder is shown.
    if (doing.act === "open") {
        wrong = openTheFolder(doing.run);

        if (wrong) {
            sayWhatIsWrong(wrong);
        }

        return;
    }

    // An installer the disc says is GOG's is run saying nothing, and the
    // page asks where the game goes first, since nothing else will.
    if (doing.act === "install" && installsQuietly(game)) {
        askWhereAGameGoes(game, doing.run);
        return;
    }

    // Any other is started in its own window and watched, and the menu
    // stays to say what it left. A preview starts nothing and says so.
    if (doing.act === "install" && !whyNothingRuns()) {
        startTheInstaller(game, doing.run, doing.from, "");
        return;
    }

    // One download can be two games: which of them, asked first.
    if (doing.act === "play" && playAsksWhichProgram(game, where, doing)) {
        return;
    }

    wrong = startIt(doing.run, doing.from, doing.args);

    if (wrong) {
        sayWhatIsWrong(wrong);
        return;
    }

    // Playing hands over to the game, and the menu has no further part in
    // it: it gets out of the way rather than sitting on top of what started.
    window.close();
}

// Whether a set's copy, its join or its wait for the next disc is under
// way, rather than the installer: the time the disc must be left alone.
function aCopyIsReadingTheDisc() {
    return !!(SET && restoring.busy && !restoring.installing);
}

