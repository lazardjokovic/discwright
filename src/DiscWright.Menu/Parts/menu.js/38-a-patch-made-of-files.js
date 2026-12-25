
// ===========================================================================
// A patch made of files.
//
// A game that is not from GOG comes as a folder of files, and its patch often
// does too: files copied over the game's, with no installer to do it. The
// owner, on 23 December 2026, asked that such a patch go on a disc and be
// installed from its menu, several of them in a row in the right order.
//
// So a game's patches of files are one button, as GOG's are, dead until the
// game is on the machine. Pressing it copies each one over the installed
// game, in the order the disc lists them, with the game's own bar.
//
// All of them every time, from the first: copied again over a game that has
// them they change nothing, and one that was cut short is made whole. And
// never the second over a first that did not arrive, because a patch is made
// for the game the one before it leaves.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Whether an add-on is a folder of files copied over the game.
function isAPatchOfFiles(addOn) {
    return !!addOn && addOn.files === 1;
}

// The add-ons a button each, with every patch of files in one where the first
// of them was: { name, runs, files: 1, patches: [...] }. Everything else is
// left as it is.
function withThePatchesOfFilesAsOne(addOns) {
    var shown = [], patches = [], at = -1, i;

    for (i = 0; i < addOns.length; i++) {
        if (!isAPatchOfFiles(addOns[i])) {
            shown.push(addOns[i]);
            continue;
        }

        if (at < 0) {
            at = shown.length;
            shown.push(null);
        }

        patches.push(addOns[i]);
    }

    if (at >= 0) {
        shown[at] = { name: whatThePatchesButtonSays(patches), runs: patches[0].runs, files: 1, patches: patches };
    }

    return shown;
}

// The version a patch's name says it goes to, or nothing: the last number
// with a dot in it, and only of something that calls itself a patch. "French
// translation 1.0" is not an update to 1.0.
function whereAPatchOfFilesGoesTo(name) {
    var versions = /(^|[^a-z])(update|patch|hotfix)/i.test(String(name)) ? String(name).match(/[0-9]+(\.[0-9]+)+[a-z]?/gi) : null;

    return versions ? versions[versions.length - 1] : "";
}

// What their one button says: where the last of them goes to, or the name of
// the only one, or how many there are.
function whatThePatchesButtonSays(patches) {
    var to = whereAPatchOfFilesGoesTo(patches[patches.length - 1].name);

    if (to) {
        return "Update to " + to;
    }

    return patches.length === 1 ? String(patches[0].name) : "Install " + patches.length + " patches";
}

// What pointing at the button says: each of them, in the order they go.
function whatThePatchesAre(patches) {
    var names = [], i;

    for (i = 0; i < patches.length; i++) {
        names.push(patches[i].name);
    }

    return names.join(", then ");
}

// The files of these patches, as paths in a set: every one the set lists
// under a patch's folder. The disc does not name them one by one to the menu,
// because a patch can be thousands of them.
//
// A file cut between two discs is listed as its pieces and joined into one:
// it is asked for as the one, which is what is copied over the game.
function theFilesOfPatchesInASet(patches, rows, joins) {
    var paths = [], pieces = {}, i, k, under;

    function isUnder(path) {
        return String(path).toLowerCase().indexOf(under) === 0;
    }

    for (i = 0; i < (joins || []).length; i++) {
        for (k = 0; k < joins[i].pieces.length; k++) {
            pieces[String(joins[i].pieces[k]).toLowerCase()] = true;
        }
    }

    for (i = 0; i < patches.length; i++) {
        under = String(patches[i].runs).toLowerCase() + "/";

        for (k = 0; k < (rows || []).length; k++) {
            if (isUnder(rows[k].path) && !pieces[String(rows[k].path).toLowerCase()]) {
                paths.push(String(rows[k].path));
            }
        }

        for (k = 0; k < (joins || []).length; k++) {
            if (isUnder(joins[k].path)) {
                paths.push(String(joins[k].path));
            }
        }
    }

    return paths;
}

// Why the patches cannot be copied, in words, or nothing.
//
// ours is whether the copy found is one the menu put there. Any other is in a
// folder somebody else's installer looks after, which the menu may not be
// allowed to write in and would leave half changed.
//
// free is -1 when it cannot be told.
function whyThePatchesCannotGo(name, ours, count, bytes, free) {
    if (!ours) {
        return "The " + name + " on this PC was not installed from a disc like this one, so these files are not copied over it. "
            + "Uninstall it and install it from this disc first.";
    }

    if (count === 0) {
        return "None of the files of this patch are on the disc.";
    }

    if (free >= 0 && free < bytes) {
        return "The drive " + name + " is on has " + bytesInWords(free) + " free, and this needs " + bytesInWords(bytes) + ".";
    }

    return "";
}

// The line under the bar and where the bar stands, as {bar, says}. at is
// which patch of how many, from nought, and percent how far all of them are.
function whatCopyingPatchesSays(name, at, of, percent, before, timeLeft) {
    var bar = Math.max(0, Math.min(100, Math.floor(Number(percent) || 0)));

    if (before > bar) {
        bar = before;
    }

    if (bar >= 99) {
        return { bar: bar, says: "Updating " + name + ". Nearly done." };
    }

    return {
        bar: bar,
        says: "Updating " + name + ". " + (of > 1 ? "Patch " + (at + 1) + " of " + of + ". " : "")
            + bar + "%." + (timeLeft ? " " + timeLeft : "")
    };
}

// What the patches left, in words.
//
// bad is how many files of the one it stopped at would not copy, missing the
// first that is not as it should be, which its name, done how many patches
// went on whole, and discOut whether the disc cannot be reached any more.
// stuck is how many files are still read-only.
//
// Never that nothing was changed: some of the files are over the game's
// already, and starting it like that is what to warn about.
function whatCopyingPatchesLeft(name, patches, done, bad, missing, discOut, stuck) {
    var to, says;

    if (done === patches.length) {
        to = whereAPatchOfFilesGoesTo(patches[patches.length - 1].name);
        says = name + " is updated" + (to ? " to " + to : "") + ".";

        return stuck > 0
            ? says + " " + stuck + (stuck === 1 ? " of its files is" : " of its files are") + " still read-only, so it may not be able to save."
            : says;
    }

    return name + " is not updated all the way, so it may not start. "
        + (discOut ? "The disc was taken out. Put it back in and press "
            : bad > 0 ? bad + (bad === 1 ? " file" : " files") + " of " + patches[done].name + " would not copy. Press "
            : missing + " of " + patches[done].name + " did not arrive. Press ")
        + whatThePatchesButtonSays(patches) + " again.";
}
