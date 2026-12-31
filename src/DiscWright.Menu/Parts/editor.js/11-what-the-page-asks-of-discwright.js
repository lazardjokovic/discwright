// ------------------------------------------- what the page asks of DiscWright
//
// xniwo, 12 December 2026: with this page open he chose another background
// in Artwork, music and extras, and the page went on showing the old one
// until it was closed and opened again; and there was no way from here to
// there. The page is written once, from the disc as it stood, and is another
// program's window. So it leaves DiscWright a note in a folder of its own,
// the way it asks for a picture to be checked, and DiscWright leaves it one
// when the disc is no longer what this page was written from.

// Puts DiscWright's own window in front. Only the window in front may hand
// that on, and when somebody presses a button here this page is that window,
// so it is done here and not by DiscWright, which Windows would only let
// flash on the taskbar.
function edBringDiscWrightForward() {
    var files, reading, which;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        reading = files.OpenTextFile(onTheDisc(theDisc(), "AUTORUN/app.txt"), 1, false, 0);
        which = parseInt(reading.ReadLine(), 10);
        reading.Close();

        if (which > 0) {
            (new ActiveXObject("WScript.Shell")).AppActivate(which);
        }
    } catch (cannotBring) {
    }
}

// Asks DiscWright for something: "artwork" to open Artwork, music and
// extras, "again" to write this page again from the disc as it is now,
// "background" to put another picture behind the menu, or none, and "font"
// to write it in a file of somebody's own, each with its path in the note.
function edAskDiscWright(what, says) {
    var files, folder, writing;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = edCheckingFolder("wanted");

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // Under another name and then given its own, so it is never read half written.
        writing = files.CreateTextFile(folder + BACKSLASH + what + ".tmp", true, true);
        writing.Write(typeof says === "string" ? says : what);
        writing.Close();

        if (files.FileExists(folder + BACKSLASH + what + ".txt")) {
            files.DeleteFile(folder + BACKSLASH + what + ".txt");
        }

        files.MoveFile(folder + BACKSLASH + what + ".tmp", folder + BACKSLASH + what + ".txt");
    } catch (cannotAsk) {
        edTell("DiscWright could not be asked from here. It is in DiscWright's own window.", true);
        return false;
    }

    edKeepWhereThePageIs();
    edBringDiscWrightForward();
    window.setTimeout(function () { edSayIfItWasNotTaken(what); }, 3000);

    return true;
}

// Whether a note left for DiscWright is still where it was left.
function edTheAskIsStillThere(what) {
    try {
        return (new ActiveXObject("Scripting.FileSystemObject")).FileExists(edCheckingFolder("wanted") + BACKSLASH + what + ".txt");
    } catch (cannotLook) {
        return false;
    }
}

// DiscWright takes each note within a second of its being left. One still
// there after three was never read, so nobody is behind this page.
//
// xniwo, 20 December 2026, with DiscWright closed and this page still open:
// "The artwork option in the menu no longer does anything, but will be stuck
// on 'artwork is opening'." DiscWright closes this page as it goes now, so
// this is for a DiscWright that went without the chance to: ended from the
// Task Manager, or fallen over.
function edSayIfItWasNotTaken(what) {
    if (edTheAskIsStillThere(what)) {
        edTell("DiscWright did not answer, so it is not open any more. Nothing arranged here from now on is kept."
            + " Open DiscWright and press Arrange the menu there.", true);
    }
}

function edOpenTheArtwork() {
    if (edAskDiscWright("artwork")) {
        edTell("Artwork, music and extras is opening in DiscWright's window. Close it there to come back here, with whatever you changed.");
    }
}

function edShowItAsItIsNow() {
    if (edAskDiscWright("again")) {
        edTell("Opening again, as the disc is now.");
    }
}

// Whether DiscWright has left its note: the disc is not what this page was written from.
function edTheDiscHasMovedOn() {
    try {
        return (new ActiveXObject("Scripting.FileSystemObject")).FileExists(onTheDisc(theDisc(), "AUTORUN/moved-on.txt"));
    } catch (cannotLook) {
        return false;
    }
}

// What DiscWright has to say to this page, said once: why a font could not
// be used, or what to know of one that could.
function edWhatDiscWrightSaid() {
    var files, note = onTheDisc(theDisc(), "AUTORUN/said.txt"), reading, said;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FileExists(note)) {
            return "";
        }

        reading = files.OpenTextFile(note, 1, false, -1);
        said = reading.AtEndOfStream ? "" : reading.ReadAll();
        reading.Close();
        files.DeleteFile(note);

        return edPlain(said);
    } catch (notYet) {
        return "";
    }
}

// Looked for now and then for as long as the page is open. The tools are
// drawn again only when the answer changes, so nothing being typed is lost.
function edLookWhetherTheDiscMovedOn() {
    var moved = edTheDiscHasMovedOn(), said = edWhatDiscWrightSaid();

    if (said !== "") {
        edTell(said, true);
    }

    if (moved !== arranging.movedOn) {
        arranging.movedOn = moved;
        edDrawTools();
    }

    window.setTimeout(edLookWhetherTheDiscMovedOn, 1500);
}

// What the tools say while the disc has moved on, or nothing.
function edTheDiscMovedOnSays() {
    if (!arranging.movedOn) {
        return "";
    }

    return "<div class=\"edNote edNow\" style=\"color: #FFD24A\">The disc has changed in DiscWright's window since this page was opened,"
        + " so this is not how it looks now. What you arranged is kept.</div>"
        + "<div class=\"edRow\">" + edB("Show it as it is now", "edShowItAsItIsNow()") + "</div>";
}

