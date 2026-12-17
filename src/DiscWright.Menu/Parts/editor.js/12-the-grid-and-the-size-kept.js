// The grid turned on, every so many pixels, or off with 0. It is how the
// menu is arranged and not how it looks, so it is kept while arranging and
// nothing of it goes into the design.
function edGrid(every) {
    arranging.grid = every;
    edDrawTheGrid();
    edDrawTools();
    edSay();
    edKeepTheDesk();
}

// The grid drawn as a point wherever two of its lines cross. Lines across
// the whole menu every ten pixels hid the menu under them, and a point is
// enough to see where a part will land. Each is a light pixel in a ring of
// dark, which shows on a bright picture and a dark one alike. Drawn on the
// menu's own pixels, so it is drawn bigger with the menu.
function edDrawTheGrid() {
    var grid = el("edGrid"), pen = grid.getContext("2d"), every = arranging.grid, x, y;

    pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
    grid.style.display = every > 0 ? "block" : "none";

    if (!(every > 0)) {
        return;
    }

    pen.fillStyle = "rgba(0, 0, 0, 0.5)";

    for (x = 0; x <= STAGE_WIDE; x += every) {
        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(x - 1, y - 1, 3, 3);
        }
    }

    pen.fillStyle = "rgba(255, 255, 255, 0.9)";

    for (x = 0; x <= STAGE_WIDE; x += every) {
        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(x, y, 1, 1);
        }
    }
}

// Another size chosen: the part chosen is drawn round again where it now is.
function edResize(size) {
    edPlaceTheDesk(size);
    edChoose(arranging.part);
    edDrawTheOutside();
    edKeepTheDesk();
}

// ------------------------------------------- the size and the grid, kept
//
// The size the menu is drawn at and the grid are how somebody arranges, not
// how the menu looks, so neither goes into the design. They were kept for as
// long as the page was open and no longer: closed and opened again, it was
// the biggest size that fits and no grid, every time (xniwo, 12 December
// 2026, "the zoom level is not remembered"). Now they are kept for this
// person, in one small file beside DiscWright's other notes, and come back
// with the next page, on any disc.

// What the file says, as the size to draw the menu at and the grid: a size
// only if it is one of those that fit now, since a screen can change, and a
// grid only as a whole number of pixels the tools could have set. Anything
// else, or nothing, is nothing kept.
function theDeskKeptIn(text, sizes) {
    var said = String(text === null || text === undefined ? "" : text).replace(/^\s+|\s+$/g, "").split(/\s+/);
    var size = Number(said[0]), grid = Number(said[1]), at, kept = { size: 0, grid: 0 };

    for (at = 0; at < (sizes || []).length; at++) {
        if (sizes[at] === size) {
            kept.size = size;
        }
    }

    if (grid > 0 && grid <= 100 && Math.floor(grid) === grid) {
        kept.grid = grid;
    }

    return kept;
}

// What the file says, as written by edKeepTheDesk.
function theDeskAsWritten(size, grid) {
    return String(size) + " " + String(grid > 0 ? grid : 0);
}

// Where it is kept: DiscWright's own folder for this person.
function edWhereTheDeskIsKept() {
    try {
        return new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%LOCALAPPDATA%") + "\\DiscWright\\Arranging.txt";
    } catch (noShell) {
        return "";
    }
}

function edReadTheDeskKept() {
    var where = edWhereTheDeskIsKept(), files, file, text = "";

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (where && files.FileExists(where)) {
            file = files.OpenTextFile(where, 1);
            text = file.AtEndOfStream ? "" : file.ReadAll();
            file.Close();
        }
    } catch (cannotRead) {
        text = "";
    }

    return text;
}

// Written whenever either changes. Not being able to write it costs only
// the next page opening as it comes.
function edKeepTheDesk() {
    var where = edWhereTheDeskIsKept(), files, folder, file;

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
        file.Write(theDeskAsWritten(arranging.size, arranging.grid));
        file.Close();
    } catch (cannotWrite) {
    }
}

