// The grid turned on, every so many pixels, or off with 0. It is how the
// menu is arranged and not how it looks, so it is kept while arranging and
// nothing of it goes into the design.
function edGrid(every, as) {
    arranging.grid = every;

    if (as === "points" || as === "squares") {
        arranging.gridAs = as;
    }

    edDrawTheGrid();
    edDrawTools();
    edSay();
    edKeepTheDesk();
}

// The grid drawn fainter, or as it comes.
function edGridFaint(faint) {
    arranging.gridFaint = faint === true;
    edDrawTheGrid();
    edDrawTools();
    edKeepTheDesk();
}

// How strongly the grid is drawn: the dark and the light of it, each out of
// 1. Points as they always were, and half that fainter. Squares are lines
// right across the menu, so they start faint and go fainter still: at the
// strength of a point, lines every ten pixels hid the menu under them.
// xniwo, discwright#98, 20 December 2026: a square grid as well, and a grid
// that can be made fainter.
function theGridsInk(as, faint) {
    var ink = as === "squares" ? { dark: 0.3, light: 0.35 } : { dark: 0.5, light: 0.9 };

    return faint ? { dark: ink.dark / 2, light: ink.light / 2 } : ink;
}

// The grid drawn as a point wherever two of its lines cross, or as squares.
// Each point is a light pixel in a ring of dark, and each line a light pixel
// beside a dark one, which shows on a bright picture and a dark one alike.
// Drawn on the menu's own pixels, so it is drawn bigger with the menu.
function edDrawTheGrid() {
    var grid = el("edGrid"), pen = grid.getContext("2d"), every = arranging.grid, x, y;
    var ink = theGridsInk(arranging.gridAs, arranging.gridFaint);

    pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
    grid.style.display = every > 0 ? "block" : "none";

    if (!(every > 0)) {
        return;
    }

    if (arranging.gridAs === "squares") {
        pen.fillStyle = "rgba(0, 0, 0, " + ink.dark + ")";

        for (x = 0; x <= STAGE_WIDE; x += every) {
            pen.fillRect(x + 1, 0, 1, STAGE_HIGH);
        }

        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(0, y + 1, STAGE_WIDE, 1);
        }

        pen.fillStyle = "rgba(255, 255, 255, " + ink.light + ")";

        for (x = 0; x <= STAGE_WIDE; x += every) {
            pen.fillRect(x, 0, 1, STAGE_HIGH);
        }

        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(0, y, STAGE_WIDE, 1);
        }

        return;
    }

    pen.fillStyle = "rgba(0, 0, 0, " + ink.dark + ")";

    for (x = 0; x <= STAGE_WIDE; x += every) {
        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(x - 1, y - 1, 3, 3);
        }
    }

    pen.fillStyle = "rgba(255, 255, 255, " + ink.light + ")";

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
// else, or nothing, is nothing kept. After them, the words "squares" and
// "faint" when the grid was drawn that way, and "message" when the disc's
// message is kept showing, and where a column was moved to and whether it is folded, and "help" while the explanations are shown, and the panels pulled out; a file without them, as every one written before
// they were, is points as they always were and the message while chosen.
function theDeskKeptIn(text, sizes) {
    var said = String(text === null || text === undefined ? "" : text).replace(/^\s+|\s+$/g, "").split(/\s+/);
    var size = Number(said[0]), grid = Number(said[1]), at, kept = { size: 0, grid: 0, as: "points", faint: false, message: false, columnsAt: { parts: null, tools: null }, menuMoved: null, windowMade: null, folded: { parts: false, tools: false }, helped: false, panels: noPanelsOut() };

    for (at = 2; at < said.length; at++) {
        if (said[at] === "squares") {
            kept.as = "squares";
        } else if (said[at] === "faint") {
            kept.faint = true;
        } else if (said[at] === "message") {
            kept.message = true;
        } else if (said[at] === "help") {
            kept.helped = true;
        } else {
            kept.columnsAt.parts = thePlaceIn(said[at], "parts") || kept.columnsAt.parts;
            kept.columnsAt.tools = thePlaceIn(said[at], "tools") || kept.columnsAt.tools;
            kept.menuMoved = theMenuMovedIn(said[at]) || kept.menuMoved;
            kept.windowMade = theWindowMadeIn(said[at]) || kept.windowMade;
            kept.folded = whatIsFoldedIn(said[at]) || kept.folded;
            aPanelReadIn(said[at], kept.panels);
        }
    }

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

// What the file says, as written by edKeepTheDesk: the grid's look only
// when it is not as it comes, so a file a page before it wrote reads alike.
function theDeskAsWritten(size, grid, as, faint, message, columnsAt, menuMoved, windowMade, folded, helped) {
    return String(size) + " " + String(grid > 0 ? grid : 0) + (as === "squares" ? " squares" : "") + (faint === true ? " faint" : "")
        + (message === true ? " message" : "") + (columnsAt ? aPlaceInWords("parts", columnsAt.parts) + aPlaceInWords("tools", columnsAt.tools) : "") + theMenuMovedInWords(menuMoved) + theWindowMadeInWords(windowMade) + whatIsFoldedInWords(folded) + (helped === true ? " help" : "");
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

// Written whenever either changes, with the size to go back to while another
// screen is looked at. Not being able to write it costs only
// the next page opening as it comes.
function edKeepTheDesk() {
    var where = edWhereTheDeskIsKept(), files, folder, file, words;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = files.GetParentFolderName(where);

        if (!where || !files.FolderExists(files.GetParentFolderName(folder))) {
            return;
        }

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // All of it first and then in one go: opening the file empties it, so
        // whatever went wrong after that would lose what was kept before.
        words = theDeskAsWritten(arranging.preview ? arranging.preview.size : arranging.size, arranging.grid, arranging.gridAs, arranging.gridFaint, arranging.messageShown, arranging.columnsAt, arranging.menuMoved, arranging.windowMade, arranging.columnsFolded, arranging.helped) + thePanelsInWords(arranging.panels);
        file = files.CreateTextFile(where, true);
        file.Write(words);
        file.Close();
    } catch (cannotWrite) {
    }
}

