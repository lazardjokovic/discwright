
// ------------------------------------- the other keys, on the page: what
// 06g-what-each-key-does.js says a key is for, done.

// Whether a key was one of these, and what it is for done.
function edDidWhatAKeyIsFor(key, ctrl, alt, shift) {
    var what = whatAKeyIsFor(key, ctrl, alt, shift), picture = arranging.part.indexOf("picture") === 0 ? Number(arranging.part.substring(7)) : -1;

    if (what === "the keys") {
        edShowTheKeys();
    } else if (what === "the next part" || what === "the part before") {
        // Not as its row is pressed: Shift is held to go back, and a row
        // pressed with it held is one more chosen.
        what = theNextPart(edThePartsListed(), arranging.part, what === "the part before");
        edGoWhereAPictureIsShown(what);
        edChoose(what);
    } else if (what === "the main menu" || what === "a game's screen") {
        if (DISC.games.length > 1) {
            edShow(what === "the main menu" ? "chooser" : "game");
        }
    } else if (what === "the grid") {
        what = theNextGrid(arranging.grid, arranging.gridAs, arranging.gridFaint);
        arranging.gridFaint = what.faint;
        edGrid(what.as ? GRID_EVERY : 0, what.as);
        what = "the grid";
    } else if (what === "the message") {
        edShowTheMessage(!arranging.messageShown);
    } else if (what === "the columns") {
        edFoldOrOpenAll();
    } else if (what && picture >= 0) {
        if (what === "forward" || what === "back") {
            edReorderPicture(picture, what === "forward" ? 1 : -1);
        } else {
            edFlipPicture(picture, what === "across" ? "flipAcross" : "flipDown");
        }
    }

    return what !== "";
}

// The menu's parts in the order the column lists them, read off the column's
// own words, so that Tab goes where the eye does.
function edThePartsListed() {
    var html = edEachPartListed(theDesign()), parts = [], found, looking = /edChooseTheRow\('([^']+)'\)/g;

    while ((found = looking.exec(html)) !== null) {
        parts.push(found[1]);
    }

    return parts;
}

// ------------------------------------------------- F1, every key there is

function edMakeTheKeys() {
    var keys = document.createElement("div");

    keys.id = "edKeys";
    keys.style.display = "none";
    document.body.appendChild(keys);

    // Internet Explorer's own help would open on F1 as well.
    document.onhelp = function () { return false; };
}

// In the middle of the window, over everything, and as big as the tools.
// Pressed again it goes.
function edShowTheKeys() {
    var keys = el("edKeys"), desk = arranging.desk, wide, high;

    if (arranging.keysShown) {
        edShutTheKeys();
        return;
    }

    arranging.keysShown = true;
    keys.innerHTML = edTheKeysSaid();
    keys.style.display = "block";
    wide = Math.min(ED_KEYS_WIDE * desk.tools, desk.wide);
    edPutATool(keys, Math.round((desk.wide - wide) / 2), 0, wide, 0, desk.tools);
    high = keys.offsetHeight * desk.tools;

    // A window too low for all of it has it from the top, and it scrolls.
    edPutATool(keys, Math.round((desk.wide - wide) / 2), Math.max(0, Math.round((desk.high - high) / 2)), wide, high > desk.high ? desk.high : 0, desk.tools);
}

var ED_KEYS_WIDE = 620;

function edShutTheKeys() {
    if (arranging.keysShown) {
        arranging.keysShown = false;
        el("edKeys").style.display = "none";
    }
}

function edShutTheKeysIfElsewhere(on) {
    while (on) {
        if (on.id === "edKeys") {
            return;
        }

        on = on.parentNode;
    }

    edShutTheKeys();
}

// While they are shown, any key puts them away and does nothing else.
function edAKeyWhileTheyAreShown() {
    if (!arranging.keysShown) {
        return false;
    }

    edShutTheKeys();
    return true;
}
