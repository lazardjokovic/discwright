// The music, behind everything, and a way to turn it off.
//
// The Windows Media Player control rather than <audio> or <bgsound>, and
// neither of those is an oversight:
//
//     <bgsound>   does nothing at all with an MP3 in current MSHTML. Silent,
//                 with no error, which is the worst way for it to fail.
//     <audio>     loads and then reports error 4, src not supported, in this
//                 document mode. Measured here on a real MP3 under mshta.
//     WMPlayer    plays it, loops it, and reports its position moving.
//
// v1 reached the same answer and left the same note. This is the player v1
// used, down to the volume.
function startTheMusic() {
    var where = onTheDisc(theDisc(), DISC.music);
    var button = document.getElementById("mute");

    if (!where) {
        return;
    }

    try {
        player = new ActiveXObject("WMPlayer.OCX");
        player.settings.setMode("loop", true);
        player.settings.volume = theVolume(DISC.musicVolume, 55);
        player.URL = where;
        player.controls.play();
    } catch (noPlayer) {
        // No Media Player on this machine. The menu is silent and everything
        // else about it works, which is better than a disc that will not open
        // because it could not find a tune.
        player = null;
        return;
    }

    button.style.display = "block";
}

// The note in the corner: the music and the menu's own sounds, off and on
// together. The press that asks for quiet is cut short with the rest.
function toggleTheSound() {
    quiet = !quiet;
    document.getElementById("mute").className = whatASmallButtonWears(quiet ? "off" : "");

    if (quiet) {
        stopASound(sounds.move);
        stopASound(sounds.press);
    }

    try {
        if (player && quiet) {
            player.controls.pause();
        } else if (player) {
            player.controls.play();
        }
    } catch (wentWrong) {
        // Pausing a tune is not worth a message.
    }
}

// The one click check against what was burned, discwright#98. Everything it
// decides lives in menu.js where cscript can hold it to account; this is
// only the button, the words landing under the panel, and the file read.

// Whether a check is already running, so a second press cannot start a
// second certutil walking the same disc.
var checking = false;

// Shown only when the disc carries a list to check against: a button that
// answers "there is nothing to check" would be a button that lies about
// what the disc can do.
//
// IN A PREVIEW TOO, when the disc is being made with a list. The preview
// folder holds the menu alone, so there is no file to look for and the
// page is told instead. It was hidden there until the corner it sits in
// could be chosen, and then a preview that left it out was a preview that
// did not show what had been chosen. Pressed, it says why nothing is
// checked.
function showTheCheck() {
    if (!DISC.onADisc) {
        if (aPreviewShowsTheCheck(DISC)) {
            document.getElementById("sums").style.display = "block";
        }

        return;
    }

    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FileExists(onTheDisc(theDisc(), "checksums.sha256"))) {
            return;
        }

        // Where it goes is settled afterwards, with whatever else is
        // showing in the corner: see placeTheCornerButtons.
        document.getElementById("sums").style.display = "block";
    } catch (cannotLook) {
        // A disc whose list cannot even be looked for still has a working
        // menu, which is worth more than this button.
    }
}

function checkThisDisc() {
    if (checking) {
        return;
    }

    // Never under a copy off the same disc. The button is drawn dead then,
    // and a press on it does nothing. Nor under an install, on a disc of any
    // kind: the two would read it at once, and both write the same line.
    if (restoring.busy) {
        return;
    }

    var preview = whyNothingIsChecked();

    if (preview) {
        sayTheCheck(preview);
        return;
    }

    var text = "";

    try {
        text = readUtf8(onTheDisc(theDisc(), "checksums.sha256"));
    } catch (unreadable) {
        sayTheCheck("The checksum list on this disc could not be read.");
        return;
    }

    var sums = sumsFrom(text);
    var trouble = sumsTrouble(sums);

    if (trouble.length > 0) {
        sayTheCheck(trouble);
        return;
    }

    checking = true;
    document.getElementById("sums").className = whatASmallButtonWears("busy");

    // The big button is dead while the check reads the disc, the mirror of
    // the check being dead under a copy, and drawn so rather than ignoring
    // a press that looks live.
    document.getElementById("doIt").parentNode.className = "btn next dead";
    document.getElementById("whereGo").className = "btn next dead";

    checkTheDisc(theDisc(), sums, sayTheCheck, function (verdict) {
        checking = false;
        document.getElementById("sums").className = whatASmallButtonWears("");
        document.getElementById("doIt").parentNode.className = "btn next";

        // The install page, if that is what is showing, knows whether there
        // is room for its button to be live.
        if (document.getElementById("whereScreen").style.display === "block") {
            whatIsAskedIsDrawnAgain();
        }

        sayTheCheck(verdict);
    });
}

function sayTheCheck(words) {
    sayUnderneath(words);
    theLineIsTheChecks = words !== null;
}

// What is at work with no window of its own, in the words Exit says in place
// of leaving, or nothing. See whyTheMenuStays in menu.js.
function whyTheMenuStaysNow() {
    return quietly.running ? whyTheMenuStays("install", quietly.game.name)
        : putting.running ? whyTheMenuStays("install", putting.game.name)
        : addOnQuietly.running ? whyTheMenuStays("install", addOnQuietly.name)
        : updateQuietly.running ? whyTheMenuStays("update", updateQuietly.name)
        : patching.running ? whyTheMenuStays("update", patching.name)
        : uninstalling.running ? whyTheMenuStays("uninstall", uninstalling.game.name)
        : "";
}

function doExit() {
    var stays = whyTheMenuStaysNow();

    // Not while something installs, updates or uninstalls out of sight.
    if (stays) {
        sayUnderneath(stays);
        return;
    }

    theCopyGoesWithTheMenu();

    // Stopped by hand, because the control outlives the window often enough
    // to leave music playing in an empty room.
    try {
        if (player) {
            player.controls.stop();
        }
    } catch (wentWrong) {
    }

    window.close();
}

// A copy of a set does not outlive its menu. Before 2.0.6 closing the menu
// part way through a disc left robocopy copying out of sight, and the half
// file it was writing looked whole to the next Install: see theCopyEnds.
// From Exit, from the cross of a menu with no frame, and from the window's
// own close.
function theCopyGoesWithTheMenu() {
    if (theSetsCopy) {
        theCopyEnds(theSetsCopy);
        theSetsCopy = null;
    }
}

window.onunload = theCopyGoesWithTheMenu;
