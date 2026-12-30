// ===========================================================================
// A set whose discs are not all fed through one drive.
//
// The menu used to look for the next disc only where it was opened from. On
// a USB stick that is a stick, and nobody can put disc 2 into a stick: both
// discs copied onto one were not seen, nor disc 2 on another stick, nor its
// image opened under another letter. Found with a real stick on 30 December
// 2026.
//
// So a disc is looked for in three places. Under the menu's own top, where
// every disc copied together has its files. In the folders beside that one,
// where each disc was given a folder. And at the top of the other drives.
// ===========================================================================

function isOneOf(numbers, number) {
    var i;

    for (i = 0; i < (numbers || []).length; i++) {
        if (numbers[i] === number) {
            return true;
        }
    }

    return false;
}

// Which discs of the set have every one of their files here, with discIn,
// whose own list this is, taken as here. Nothing when that is the only one:
// it is then a disc, and says nothing a disc does not.
//
// sizeOf answers as it does for setScan. A disc is given up at its first
// file that is not here, so a real disc is asked one question for each of
// the others and is not read through.
function theDiscsThatAreHere(rows, discIn, sizeOf) {
    var discs = theDiscsOf(rows || []);
    var gone = {};
    var here = [];
    var i, row;

    for (i = 0; i < (rows || []).length; i++) {
        row = rows[i];

        if (row.disc !== discIn && !gone[row.disc] && sizeOf(row.path) !== row.bytes) {
            gone[row.disc] = true;
        }
    }

    for (i = 0; i < discs.length; i++) {
        if (discs[i] === discIn || !gone[discs[i]]) {
            here.push(discs[i]);
        }
    }

    return here.length > 1 ? here : [];
}

// How the files of a set are asked for as the menu opens, before there is
// anything on the screen. A game that is a folder can be many thousands of
// them, and asking each its size took a second and a half for five thousand,
// measured on 30 December 2026. Whether one is there takes a quarter of that.
// So of a long list the small files are only asked whether they are there,
// and every one of a megabyte or more still has its size read.
function sizeOfManyUnder(files, dir, rows) {
    var sizeOf = sizeOfUnder(files, dir);
    var small = {};
    var i;

    for (i = 0; rows.length > 1000 && i < rows.length; i++) {
        if (rows[i].bytes < 1048576) {
            small[rows[i].path] = rows[i].bytes;
        }
    }

    return function (path) {
        return typeof small[path] === "number"
            ? (files.FileExists(onTheDisc(dir, path)) ? small[path] : -1)
            : sizeOf(path);
    };
}

// Whether the whole set is here as whole files: every disc, and nothing cut
// between two of them. It is then one big disc, and there is nothing to put
// back together before a game installs.
//
// The disc whose list this is was taken as here, which is not enough for
// this: a copy that was stopped half way has the list and not the files, and
// nothing would notice until an installer did.
function aSetIsOneBigDisc(rows, joins, here, discIn, sizeOf) {
    var i;

    if (!here || here.length < 2 || here.length !== theDiscsOf(rows).length || (joins || []).length) {
        return false;
    }

    for (i = 0; i < rows.length; i++) {
        if (rows[i].disc === discIn && sizeOf(rows[i].path) !== rows[i].bytes) {
            return false;
        }
    }

    return true;
}

// The drives worth looking at, out of all there are: {letter, kind}, the
// kind being FileSystemObject's. Sticks and cards, hard drives, which is
// what a large USB drive says it is, and optical drives, which is what an
// opened image says it is. Never a network drive, which can hold a look up
// for a minute, nor A and B, which grind. And never the one at home, which
// is looked at by itself.
function theDrivesToLookAt(drives, home) {
    var own = String(home || "").substring(0, 2).toUpperCase();
    var roots = [];
    var i, letter, kind;

    for (i = 0; i < drives.length; i++) {
        letter = String(drives[i].letter).toUpperCase();
        kind = drives[i].kind;

        if ((kind === 1 || kind === 2 || kind === 4) && letter !== "A" && letter !== "B" && letter + ":" !== own) {
            roots.push(letter + ":" + BACKSLASH);
        }
    }

    return roots;
}

// Everywhere else a disc of the set may be. The letters and the kinds of the
// drives are asked and no drive is touched; the folders beside are only
// there when the menu was not opened from the top of a drive.
function otherPlacesToLook(home) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var drives = [], beside = [];
    var each, up, path;

    try {
        for (each = new Enumerator(files.Drives); !each.atEnd(); each.moveNext()) {
            drives.push({ letter: each.item().DriveLetter, kind: each.item().DriveType });
        }
    } catch (noDrives) {
    }

    try {
        up = files.GetParentFolderName(String(home));

        for (each = new Enumerator(up ? files.GetFolder(up).SubFolders : []); up && !each.atEnd(); each.moveNext()) {
            path = String(each.item().Path);

            // A percent would be read by the command as the name of something.
            if (path.toLowerCase() !== String(home).toLowerCase() && path.indexOf("%") < 0
                    && files.FileExists(onTheDisc(path, "Disc set.txt"))) {
                beside.push(path);
            }
        }
    } catch (noFolders) {
    }

    return beside.concat(theDrivesToLookAt(drives, home));
}

// A look at all of those, as one job and never from the page, for the same
// reason lookAtTheDisc is one. Apart from the look at home, so that a drive
// that takes a minute to say it cannot read its disc holds up nothing.
function lookInThosePlaces(places) {
    var temp = new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%TEMP%");
    var name = "dwlook_" + (new Date()).getTime() + "_" + Math.floor(Math.random() * 1000000) + "_";
    var commands = [], copies = [];
    var i, from;

    for (i = 0; i < places.length; i++) {
        from = setQuote(onTheDisc(places[i], "Disc set.txt"));
        copies.push(onTheDisc(temp, name + i + ".txt"));
        commands.push("(if exist " + from + " copy /y " + from + " " + setQuote(copies[i]) + " >nul)");
    }

    return { job: startAJob(commands.join(" & ")), places: places, copies: copies, since: (new Date()).getTime() };
}

// What that look found, once its job is done: {number, root} for each place
// with a disc of this very set in it.
//
// It has to say so itself. A disc put into the drive when it was asked for
// goes by its number when it carries no set id, as those of before the id
// do. Nobody put these anywhere: an old disc 2 of another game, left in the
// other drive, was read in place of this set's on the test machine.
function whatThoseLooksFound(look, setId) {
    var found = [];
    var i, number, text;

    for (i = 0; i < look.places.length; i++) {
        // Only the first has the job's flag to put away.
        text = whatTheLookFound({ job: look.job, copy: look.copies[i] });
        number = setId && whichSetTheFileSays(text) === setId ? whichDiscTheSetFileSays(text) : 0;

        if (number > 0) {
            found.push({ number: number, root: look.places[i] });
        }
    }

    return found;
}

// Which disc to read now, and where: {number, root}, with no root for the
// menu's own. wanted is the discs still to come; own is the disc at home, 0
// for none; here is theDiscsThatAreHere; elsewhere is whatThoseLooksFound.
//
// Home before anywhere else. With none of the wanted ones anywhere it is
// what is at home, as it was when that was the only place looked at.
function whichDiscToRead(wanted, own, here, elsewhere) {
    var i, k;

    if (isOneOf(wanted, own)) {
        return { number: own, root: "" };
    }

    for (i = 0; i < wanted.length; i++) {
        if (own > 0 && isOneOf(here, wanted[i])) {
            return { number: wanted[i], root: "" };
        }
    }

    for (i = 0; i < wanted.length; i++) {
        for (k = 0; k < elsewhere.length; k++) {
            if (elsewhere[k].number === wanted[i]) {
                return elsewhere[k];
            }
        }
    }

    return { number: own, root: "" };
}

// The line of a game whose discs are all here before anything is pressed:
// it said Install asks for each disc in turn, and none is asked for.
function everyDiscIsHereSays(scan) {
    return (scan.ok > 0 ? "Part of it is copied already, and every disc of it is here. " : "Every disc of it is here. ")
        + "Install does the rest.";
}

// A disc just finished with the next one here already: no tray opens.
function theNextDiscIsHereSays(number, bytes, nextDisc) {
    return discCopiedSays(number, bytes) + " Disc " + nextDisc + " is here too, and is next.";
}
