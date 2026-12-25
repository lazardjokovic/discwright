// A patch made of files: the page's part.
//
// Pressing the button copies each of a game's patches over the installed
// game, one after the other, with the game's bar. Everything that decides and
// every word is in menu.js under "A patch made of files". What is here copies
// and draws.
var patching = {
    running: false,
    game: null,
    name: "",           // the game's name
    patches: [],
    items: [],          // the files of each patch, with sizes
    from: "",           // the disc, or the folder the patches were fetched to
    folder: "",         // where the game is
    all: 0,             // what all of them come to
    before: 0,          // what the patches that have gone came to
    at: 0,              // which patch is copying, from nought
    stuck: 0,
    progress: null,
    percent: 0,
    samples: []
};

// patches in their order, over the game that is on the machine. from is the
// disc, or the copy they were fetched to.
function putThePatchesOn(game, which, says, patches, from) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var there = whereTheGameIs(game.match || game.name);
    var items = [], count = 0, all = 0, i, why;

    for (i = 0; i < patches.length; i++) {
        items.push(whatThereIsToCopy(files, whereAPatchIs(from, patches[i]), null));
        count += items[i].length;
        all += howMuchInAll(items[i]);
    }

    why = there
        ? whyThePatchesCannotGo(game.name, there.ofFiles === true, count, all, whatTheDriveOfAFolderIs(there.dir).free)
        : "";

    if (!there || why) {
        if (why) {
            alert(why);
        }

        return;
    }

    patching.running = true;
    patching.game = game;
    patching.name = game.name;
    patching.patches = patches;
    patching.items = items;
    patching.from = from;
    patching.folder = there.dir;
    patching.all = all;
    patching.before = 0;
    patching.at = 0;
    patching.stuck = 0;
    patching.percent = 0;
    patching.samples = [];
    patching.progress = { done: 0, all: all, copying: "", startedAt: 0, rate: 0 };

    // Everything is held until they are on, as it is for an update of GOG's.
    addOnRunning = { game: game, which: which, name: says };
    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    document.getElementById("doIt").parentNode.className = "btn next dead";
    theUninstallButtonIsLookedAtAgain();
    withdrawTheCopysOffer();
    showAddOnsOf(game);
    drawAQuietInstall(whatCopyingPatchesSays(patching.name, 0, patches.length, 0, 0, ""));
    window.setTimeout(lookAtThePatches, 1000);
    copyTheNextPatch(files);
}

function whereAPatchIs(from, patch) {
    return String(onTheDisc(from, patch.runs)).split("/").join(BACKSLASH);
}

function copyTheNextPatch(files) {
    copyAGameOff({
        files: files,
        items: patching.items[patching.at],
        from: whereAPatchIs(patching.from, patching.patches[patching.at]),
        destination: patching.folder,

        // In place of what is there, whatever its size and date say.
        over: true,
        say: function (progress) {
            // Out of all the patches and not of this one: it is one bar.
            progress.done += patching.before;
            progress.all = patching.all;
            patching.progress = progress;
        },
        after: function (bad, stuck) {
            // Asked of each as it lands. The next one may bring the same file
            // at another size, and asked at the end it was missing from this.
            var missing = everythingArrived(files, patching.items[patching.at], patching.folder);

            patching.stuck += stuck;

            if (bad > 0 || missing) {
                thePatchesAreOver(patching.at, bad, missing);
                return;
            }

            patching.before += howMuchInAll(patching.items[patching.at]);
            patching.at++;

            if (patching.at < patching.patches.length) {
                copyTheNextPatch(files);
                return;
            }

            thePatchesAreOver(patching.at, 0, null);
        }
    });
}

function lookAtThePatches() {
    var now, said;

    if (!patching.running) {
        return;
    }

    now = (new Date()).getTime();
    said = whatCopyingPatchesSays(
        patching.name, patching.at, patching.patches.length,
        restoreBarPercent(patching.progress, now), patching.percent,
        howLongAQuietInstallHasLeft(patching.samples, patching.all, 100));

    patching.percent = said.bar;
    patching.samples.push({ at: now, read: said.bar / 100 * patching.all });
    drawAQuietInstall(said);
    window.setTimeout(lookAtThePatches, 1000);
}

function thePatchesAreOver(done, bad, missing) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var game = patching.game;
    var onScreen = gameAt(DISC.games, showing);
    var discOut = done < patching.patches.length
        && !files.FolderExists(whereAPatchIs(patching.from, patching.patches[done]));
    var left = whatCopyingPatchesLeft(
        patching.name, patching.patches, done, bad, missing, discOut, patching.stuck);

    patching.running = false;
    addOnRunning = null;
    restoring.busy = false;
    restoring.installing = false;

    document.getElementById("restoreBar").style.display = "none";
    document.getElementById("restoreBarIn").style.filter = "";

    // Whichever game is on screen gets its buttons back, because all of
    // them were held.
    if (SET) {
        showTheSet(onScreen);
    } else {
        sayOnTheBigButton(whatTheBigButtonSays(onScreen));
        document.getElementById("doIt").parentNode.className = "btn next";
    }

    if (onScreen) {
        showAddOnsOf(onScreen);
    }

    sayUnderneath(left);
    fitTheAddOns();

    // They may have come from a copy fetched for them alone, which has no
    // other moment at which it could be offered back.
    if (onScreen === game) {
        offerTheCopyThatIsThere(game);
    }
}
