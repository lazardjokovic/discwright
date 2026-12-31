// ------------------------------------------------------------ pictures, checked first
//
// A picture from anywhere on the machine, a part's or one chosen here, is
// never shown as it was given. This page is drawn by the old Internet
// Explorer engine, and a picture made to attack its decoder is the one way
// left for a part somebody else made to do harm. So the page writes the
// picture's name into a folder beside itself and waits: DiscWright, which
// follows this page while it is open, reads the picture with Windows' current
// decoder and writes it again from its pixels alone, and only that copy is
// shown. The design goes on naming the picture where it is, because that is
// what the project keeps; only what is drawn here changes.
//
// The folders and the file names are the app's, in PicturesThePageAsksFor.

// A very big one is made smaller first, which took up to four seconds on a
// quick PC, and a menu may carry twenty. So a minute, and past the first
// moments the page says what it is waiting for.
var PICTURE_CHECK_WAITS = 60000;
var PICTURE_CHECK_IS_SAID_AFTER = 1500;
var PICTURE_BEING_MADE_READY = "DiscWright is getting that picture ready. A very big one takes a few seconds.";

var pictureChecks = {
    pictures: {},      // each picture asked about, by its path in lower case: { number, kind, path, state, copy, since }
    asked: 0,          // how many have been asked, which numbers the next
    timer: null        // the timer that looks for answers while any are awaited
};

// The copy of a picture to show in its place, or "" while there is none yet.
// The first time a picture is wanted, the check is asked for.
function theCheckedCopyOf(path) {
    var seen = pictureChecks.pictures[String(path).toLowerCase()];

    if (!seen) {
        seen = edAskForTheCheck(String(path));
    }

    return seen.state === "ready" ? seen.copy : "";
}

// What design.js shows a picture from a drive as, from the moment this page loads.
showAPictureFromADrive = theCheckedCopyOf;

// Whether a picture's check has come back, either way.
function edTheCheckIsDone(path) {
    var seen = pictureChecks.pictures[String(path).toLowerCase()];

    return !!seen && seen.state !== "asked";
}

// The folder of this page's that the app reads, or writes into.
function edCheckingFolder(which) {
    return onTheDisc(theDisc(), "AUTORUN/" + which);
}

function edAskForTheCheck(path) {
    var seen, files, folder, number, kind, writing;

    pictureChecks.asked++;
    number = pictureChecks.asked;
    kind = (/\.[A-Za-z]+$/.exec(path) || [""])[0].toLowerCase();
    seen = { number: number, kind: kind, path: path, state: "asked", copy: "", since: (new Date()).getTime() };
    pictureChecks.pictures[path.toLowerCase()] = seen;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = edCheckingFolder("asked");

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // Written under another name and then given its own, so the app never
        // reads one half written. In Unicode, so an accented folder survives.
        writing = files.CreateTextFile(folder + BACKSLASH + number + ".tmp", true, true);
        writing.Write(path);
        writing.Close();
        files.MoveFile(folder + BACKSLASH + number + ".tmp", folder + BACKSLASH + number + ".txt");
    } catch (cannotAsk) {
        seen.state = "no";
        edTell("That picture could not be checked, so it is not shown: " + theNameAlone(path), true);
        return seen;
    }

    edLookForTheChecksSoon();

    return seen;
}

// The kind of picture a check's answer came as, or "" while there is none:
// its own, and for a WebP, which this page cannot draw, the GIF or the PNG
// DiscWright wrote it as. A video is always written as an MP4.
function edTheCopyCameAs(files, folder, seen) {
    var kinds = seen.kind === ".webp" ? [".gif", ".png"] : aVideoOfTheDesign(seen.path, true) ? [".mp4"] : [seen.kind], at;

    for (at = 0; at < kinds.length; at++) {
        if (files.FileExists(folder + BACKSLASH + seen.number + kinds[at])) {
            return kinds[at];
        }
    }

    return "";
}

function edLookForTheChecksSoon() {
    if (!pictureChecks.timer) {
        pictureChecks.timer = window.setTimeout(edLookForTheChecks, 250);
    }
}

// What has come back. The menu is drawn again when anything has, so a
// picture appears as soon as its copy is there.
function edLookForTheChecks() {
    var files, folder, key, seen, waiting = false, slow = false, arrived = false, now = (new Date()).getTime();

    pictureChecks.timer = null;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
    } catch (cannotLook) {
        return;
    }

    folder = edCheckingFolder("checked");

    for (key in pictureChecks.pictures) {
        if (!pictureChecks.pictures.hasOwnProperty(key) || pictureChecks.pictures[key].state !== "asked") {
            continue;
        }

        seen = pictureChecks.pictures[key];

        if (edTheCopyCameAs(files, folder, seen)) {
            seen.state = "ready";
            seen.copy = folder + BACKSLASH + seen.number + edTheCopyCameAs(files, folder, seen);
            arrived = true;
        } else if (files.FileExists(folder + BACKSLASH + seen.number + ".no")) {
            seen.state = "no";
            arrived = true;
            edTell(edWhyItWasRefused(files, folder + BACKSLASH + seen.number + ".no") + ", so it is not shown: " + theNameAlone(seen.path), true);
        } else if (now - seen.since > PICTURE_CHECK_WAITS) {
            seen.state = "no";
            arrived = true;
            edTell("DiscWright did not check that picture, so it is not shown. Arrange the menu from DiscWright's window: "
                + theNameAlone(seen.path), true);
        } else {
            waiting = true;
            slow = slow || now - seen.since > PICTURE_CHECK_IS_SAID_AFTER;
        }
    }

    if (slow && !arranging.told) {
        edTell(PICTURE_BEING_MADE_READY);
    } else if (!waiting && arranging.told === PICTURE_BEING_MADE_READY) {
        edTell("");
    }

    if (arrived) {
        edChanged();
    }

    if (waiting) {
        edLookForTheChecksSoon();
    }
}

// Why DiscWright refused a picture, as it wrote it into its answer: that it
// is 250 MB and may be 200, say. What was always said when it wrote nothing.
function edWhyItWasRefused(files, answer) {
    var reading, why = "";

    try {
        reading = files.OpenTextFile(answer, 1, false, 0);

        if (!reading.AtEndOfStream) {
            why = reading.ReadLine();
        }

        reading.Close();
    } catch (cannotRead) {
    }

    return why.length > 0 ? why : "That picture would not open as a picture";
}

// A picture refused before is asked about afresh when somebody chooses it
// again. It was remembered as refused for as long as the page was open: the
// second choosing said nothing at all, and a picture made smaller in the
// meantime, or one DiscWright had been too busy to check, was never taken
// until the page was opened again.
function edAskAfresh(path) {
    var key = String(path).toLowerCase();

    if (pictureChecks.pictures[key] && pictureChecks.pictures[key].state === "no") {
        delete pictureChecks.pictures[key];
    }
}

// Calls then with the copy of a picture once its check has come back, or
// with "" when it was refused. At once when it already has.
function edWhenChecked(path, then) {
    var copy = theCheckedCopyOf(path);

    if (edTheCheckIsDone(path)) {
        then(copy);
        return;
    }

    window.setTimeout(function () { edWhenChecked(path, then); }, 250);
}

