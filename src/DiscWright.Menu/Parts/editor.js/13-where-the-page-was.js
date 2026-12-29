// ------------------------------------------------- where the page was
//
// What the page asks of DiscWright can end in DiscWright writing the page
// again: another window, which opened in the middle of the screen whatever
// corner the one that asked had been dragged to. Seen on 13 December 2026,
// the day the asking was built. So a page that asks leaves a note of where
// it is, beside the note of its size, and the next page to open goes there.
// The note is used once and is good for an hour: a page opened tomorrow by
// hand opens in the middle, as a page always has.
//
// The page knows how big the main screen is and nothing of any other, so a
// place beside the main screen is believed only when DiscWright, which can
// ask Windows, has added to the note that a screen is there. Without that a
// page on a second screen came back on the first: seen on 29 December 2026.

var A_PAGES_PLACE_IS_GOOD_FOR = 60 * 60 * 1000;

// What DiscWright adds to the note when a screen is where it says.
var A_SCREEN_IS_THERE = "seen";

// What the note says: where the inside of the window is, and when.
function whereThePageIsAsWritten(left, top, now) {
    return String(Math.round(left)) + " " + String(Math.round(top)) + " " + String(now);
}

// Where the note sends a page, or null for the middle: a note that is not
// three whole numbers, one older than an hour or from a clock ahead of this
// one, and a place that would leave the window off this screen or with its
// top out of reach are all no place at all. One DiscWright has seen a screen
// under is a place wherever it is.
function whereThePageGoes(text, now, screenWide, screenHigh) {
    var said = String(text === null || text === undefined ? "" : text).replace(/^\s+|\s+$/g, "").split(/\s+/);
    var left = Number(said[0]), top = Number(said[1]), when = Number(said[2]);

    if ((said.length !== 3 && !(said.length === 4 && said[3] === A_SCREEN_IS_THERE)) || !/^-?\d+$/.test(said[0]) || !/^-?\d+$/.test(said[1]) || !/^\d+$/.test(said[2])) {
        return null;
    }

    if (when > now || now - when > A_PAGES_PLACE_IS_GOOD_FOR) {
        return null;
    }

    if (said.length === 3 && (left < 0 || top < 0 || left > screenWide - 200 || top > screenHigh - 100)) {
        return null;
    }

    return { left: left, top: top };
}

// Where a window is asked to go so that its inside ends up where it was
// wanted: moveTo places the frame, and what is read back is the inside, so
// the first move is out by the frame, and by exactly how much is known only
// once it has been made.
function whereToMoveAWindowWithAFrame(wanted, cameOut) {
    return { left: wanted.left - (cameOut.left - wanted.left), top: wanted.top - (cameOut.top - wanted.top) };
}

function edWhereThePlaceIsKept() {
    var desk = edWhereTheDeskIsKept();

    return desk ? desk.replace(/Arranging\.txt$/, "ArrangingAt.txt") : "";
}

// Written as the page asks. Not being able to write it costs only the next
// page opening in the middle.
function edKeepWhereThePageIs() {
    var where = edWhereThePlaceIsKept(), files, folder, file;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = files.GetParentFolderName(where);

        if (!where || !files.FolderExists(files.GetParentFolderName(folder))) {
            return;
        }

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        file = files.CreateTextFile(where, true);
        file.Write(whereThePageIsAsWritten(window.screenLeft, window.screenTop, new Date().getTime()));
        file.Close();
    } catch (cannotWrite) {
    }
}

// Read as the page opens, and thrown away whatever it says, so it places
// one page and no more.
function edGoWhereThePageWas() {
    var where = edWhereThePlaceIsKept(), files, file, text = "", to, again;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!where || !files.FileExists(where)) {
            return;
        }

        file = files.OpenTextFile(where, 1);
        text = file.AtEndOfStream ? "" : file.ReadAll();
        file.Close();
        files.DeleteFile(where);

        to = whereThePageGoes(text, new Date().getTime(), screen.availWidth, screen.availHeight);

        if (!to) {
            return;
        }

        window.moveTo(to.left, to.top);
        again = whereToMoveAWindowWithAFrame(to, { left: window.screenLeft, top: window.screenTop });

        if (again.left !== to.left || again.top !== to.top) {
            window.moveTo(again.left, again.top);
        }
    } catch (cannotPlace) {
    }
}

