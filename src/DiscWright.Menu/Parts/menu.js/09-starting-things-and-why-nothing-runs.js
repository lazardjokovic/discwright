// Whether this is a disc or a preview of one.
//
// A preview stages the menu, the artwork and the music and nothing else: no
// installer, no manual, no extras. Every button therefore points at a file
// that is not there, and pressing one used to produce whatever Windows says
// about a missing path, which reads as the disc being broken rather than as
// the preview doing its job.
//
// A variable rather than a look at DISC, because DISC lives in the page and
// the page cannot be tested: an HTA is invisible to UI Automation, so nothing
// can press its buttons. This file runs under cscript, where there is no page
// at all.
var thisIsADisc = true;

// Said by the page when it is drawing a preview.
function thisIsAPreview() {
    thisIsADisc = false;
}

// Why nothing runs, or null when things do.
function whyNothingRuns() {
    return thisIsADisc
        ? null
        : "This is a preview of the menu. Nothing starts from here, because the disc has not been made yet.";
}

// Why nothing is checked, or null when a check can run.
//
// A preview shows the check button where it will sit on the disc, since the
// corner it sits in can be chosen and nobody should have to build a disc to
// see it. Pressed there it says this, rather than failing to read a list
// that has not been written yet.
function whyNothingIsChecked() {
    return thisIsADisc
        ? null
        : "This is a preview of the menu. There is nothing to check, because the disc has not been made yet.";
}

// Whether a preview shows the check button: only for a disc being made with
// a list to check against, which only a real true says.
function aPreviewShowsTheCheck(disc) {
    return !!disc && disc.checksums === true;
}

// Starts something, and says what went wrong rather than nothing.
//
// Here rather than in the page because the page cannot be tested: an HTA is
// invisible to UI Automation, so nothing can press its buttons. What lives
// here runs under cscript against a real executable.
//
// Returns null when it started, or a sentence for the page to show.
//
// What follows the program is passed after it as it stands: GOG's own launch
// arguments, quoted by GOG already, such as DOSBox's -conf "..\dosbox.conf".
function startIt(what, from, args) {
    var shell;
    var preview = whyNothingRuns();

    if (preview) {
        return preview;
    }

    if (!what || String(what).length === 0) {
        return "There is nothing on this disc for that button to start.";
    }

    // Looked for before anything runs. Handed a path that is not there,
    // Windows answered with "That would not start: ... (0)", a number that
    // means nothing to anybody, which is what the owner met pressing Manual
    // on disc 2 of his set on 2026-11-10.
    if (thereIsNo(what, false)) {
        return "That file is not where the menu expected it: " + what;
    }

    try {
        shell = new ActiveXObject("WScript.Shell");
    } catch (noShell) {
        return "This machine will not let the menu start anything.";
    }

    // The folder it starts in, and then straight back out of it. Left there,
    // the menu itself was standing in the copy of the installer, and Windows
    // will not remove a folder a running program is standing in: Remove the
    // copy took every file and then said "Permission denied" about the
    // folder, the owner's set on 2026-11-10. What was started keeps the
    // folder it was started in either way.
    var was = "";

    if (from && String(from).length > 0) {
        try {
            was = shell.CurrentDirectory;
            shell.CurrentDirectory = from;
        } catch (cannotGoThere) {
            // An installer run from the wrong folder still installs. Not being
            // able to get there is not a reason to refuse to try.
        }
    }

    try {
        // Quoted, because the path has spaces in it more often than not, and
        // not waited for, because the menu has no further part in it.
        shell.Run('"' + what + '"' + (args && String(args).length > 0 ? " " + args : ""), 1, false);
        return null;
    } catch (wrong) {
        return "That would not start: " + what + " (" + wrong.message + ")";
    } finally {
        if (was.length > 0) {
            try {
                shell.CurrentDirectory = was;
            } catch (cannotGoBack) {
            }
        }
    }
}

// Whether a file, or a folder when folder is true, is certainly missing.
// False when it cannot be told, because a machine that will not let the menu
// look should still be allowed to try.
function thereIsNo(path, folder) {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");

        return folder ? !files.FolderExists(String(path)) : !files.FileExists(String(path));
    } catch (cannotLook) {
        return false;
    }
}

