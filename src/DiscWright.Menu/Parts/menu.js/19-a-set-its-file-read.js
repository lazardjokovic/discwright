// ===========================================================================
// A set: putting the game back together.
//
// A game bigger than one disc is spread across several, and no disc in a set
// can install it on its own. Every disc carries "Disc set.txt", which names
// every file on every disc with its size and hash, and any cut file with the
// pieces it goes back together from. The menu reads that file once, copies
// each disc's share into one folder on the hard drive, asks for the next
// disc, joins the pieces after the last one, and then installs from the
// folder. From the person's side the button says "Install, disc 1 of 3" and
// the rest is the installer's business, which is how a game on several discs
// always worked.
//
// Nothing in here touches the page. The engine takes callbacks for what to
// say and what to do when it is done, so cscript can run it against real
// folders and the page can draw it.
// ===========================================================================

// The rows of the set file: every file on every disc.
//
// A row is a line that starts with a digit and holds a star, which is the
// rule all three readers of the file keep. Everything after the star is the
// name, because a file name can hold spaces and splitting on them would cut
// it in half.
function setRowsFrom(text) {
    var rows = [];
    var lines = String(text || "").split("\n");
    var i, line, star, head, k, kept;

    for (i = 0; i < lines.length; i++) {
        line = lines[i].replace(/\r$/, "");

        if (line.length === 0 || line.charAt(0) < "0" || line.charAt(0) > "9") {
            continue;
        }

        star = line.indexOf("*");

        if (star < 0) {
            continue;
        }

        head = line.substring(0, star).split(" ");
        kept = [];

        for (k = 0; k < head.length; k++) {
            if (head[k].length) {
                kept.push(head[k]);
            }
        }

        if (kept.length < 3) {
            continue;
        }

        rows.push({
            disc: parseInt(kept[0], 10),
            sha256: kept[1],
            bytes: parseFloat(kept[2]),
            path: line.substring(star + 1)
        });
    }

    return rows;
}

// The files that were cut to fit, and the pieces each goes back together
// from, read off the JOIN and PART lines the row parser walks past because
// they start with a letter.
//
//   JOIN <sha256 of the finished file> <bytes> *name
//   PART <n> *name.dwpart01
function setJoinsFrom(text) {
    var joins = [];
    var lines = String(text || "").split("\n");
    var i, line, star, head, bits, k, current = null;

    for (i = 0; i < lines.length; i++) {
        line = lines[i].replace(/\r$/, "");
        star = line.indexOf("*");

        if (star < 0) {
            continue;
        }

        head = line.substring(0, star);

        if (head.substring(0, 5) === "JOIN ") {
            bits = [];
            head = head.substring(5).split(" ");

            for (k = 0; k < head.length; k++) {
                if (head[k].length) {
                    bits.push(head[k]);
                }
            }

            if (bits.length < 2) {
                continue;
            }

            current = { path: line.substring(star + 1), sha256: bits[0], bytes: parseFloat(bits[1]), pieces: [] };
            joins.push(current);
        } else if (head.substring(0, 5) === "PART " && current) {
            current.pieces.push(line.substring(star + 1));
        }
    }

    return joins;
}

// Which disc of the set a set file belongs to, from its own "disc N of M"
// line, or 0 when it has none. Read off the disc rather than baked into the
// menu, because one menu drives the whole set: disc 1's page stays open while
// disc 2 goes into the drive, and the only thing it asks the drive is which
// disc is in it.
function whichDiscTheSetFileSays(text) {
    var match = String(text || "").match(/^\s*disc\s+(\d+)\s+of\s+(\d+)\./im);

    return match ? parseInt(match[1], 10) : 0;
}

// The id of the set a set file was written for, or nothing on a disc made
// before there was one. It is worked out from every file on every disc, so
// it is the same on all the discs of a set and on no other.
function whichSetTheFileSays(text) {
    var match = String(text || "").match(/^\s*Set id\s+([0-9a-f]+)\s*$/im);

    return match ? match[1].toLowerCase() : "";
}

// Whether a set file is from another set than the one this menu is
// installing. Only when both say who they are: a disc that does not is
// taken by its number, as every disc was before 27 December 2026.
function isAnotherSets(text, setId) {
    var its = whichSetTheFileSays(text);

    return its !== "" && String(setId || "") !== "" && its !== setId;
}

// Which disc of this set a set file is from, or 0 when it is from none.
//
// The number alone is not enough. Two sets of the same game have the same
// file names, so disc 3 of the other one was taken for this one's, and an
// installer put together from both was started.
function whichDiscOfThisSet(text, setId) {
    return isAnotherSets(text, setId) ? 0 : whichDiscTheSetFileSays(text);
}

// How many discs the set file says there are, or 0.
function howManyDiscsTheSetFileSays(text) {
    var match = String(text || "").match(/^\s*disc\s+(\d+)\s+of\s+(\d+)\./im);

    return match ? parseInt(match[2], 10) : 0;
}

// Where the set stands in the folder it is being put back into.
//
// sizeOf answers a path relative to that folder with the file's size, or a
// negative number when the file is not there, so this can be asked of a
// real folder and of a written list alike.
function setScan(rows, joins, discIn, sizeOf) {
    var scan = {
        total: rows.length, ok: 0, missing: 0, bad: 0, need: [], pending: 0,
        complete: false, mineTotal: 0, mineHere: 0, bytes: 0, discs: 0
    };
    var joined = {};
    var needed = {};
    var i, k, row, got, all, join;

    // A piece whose finished file is already here is not missing: it was
    // used and deleted. And every piece here with the file not yet joined is
    // work still to do on this machine, not a disc still to come.
    for (i = 0; i < joins.length; i++) {
        join = joins[i];

        if (sizeOf(join.path) === join.bytes) {
            for (k = 0; k < join.pieces.length; k++) {
                joined[join.pieces[k]] = true;
            }
        } else {
            all = true;

            for (k = 0; k < join.pieces.length; k++) {
                if (sizeOf(join.pieces[k]) < 0) {
                    all = false;
                    break;
                }
            }

            if (all) {
                scan.pending++;
            }
        }
    }

    for (i = 0; i < rows.length; i++) {
        row = rows[i];
        scan.bytes += row.bytes;

        if (row.disc > scan.discs) {
            scan.discs = row.disc;
        }

        if (row.disc === discIn) {
            scan.mineTotal++;
        }

        if (joined[row.path]) {
            scan.ok++;

            if (row.disc === discIn) {
                scan.mineHere++;
            }

            continue;
        }

        got = sizeOf(row.path);

        if (got < 0) {
            scan.missing++;
            needed[row.disc] = true;
            continue;
        }

        // A half-copied file is the likeliest thing to go wrong, and it is a
        // different problem from a disc nobody has put in yet.
        if (got !== row.bytes) {
            scan.bad++;
            needed[row.disc] = true;
            continue;
        }

        scan.ok++;

        if (row.disc === discIn) {
            scan.mineHere++;
        }
    }

    for (i = 1; i <= scan.discs; i++) {
        if (needed[i]) {
            scan.need.push(i);
        }
    }

    scan.complete = scan.total > 0 && scan.ok === scan.total && scan.pending === 0;

    return scan;
}

// The rows that are the game, with the disc's own files taken out.
//
// The set file lists every file on every disc, the menu and the autorun
// included, because that is what it is for: any one disc can say what the
// whole set should be. None of that belongs in the folder the game is put
// back into. Found on the first real set: AUTORUN, Start Here.hta and
// autorun.inf would have been copied in beside the installer, and the
// installer has to run in a folder holding nothing but the game.
//
// ours is the list the disc carries of its own names, the same one that
// keeps them out of a copy of a game that stands alone.
function theGamesPartOf(rows, ours) {
    var kept = [];
    var i, k, top, mine;

    for (i = 0; i < rows.length; i++) {
        top = String(rows[i].path).split("/")[0].toLowerCase();
        mine = false;

        for (k = 0; k < (ours || []).length; k++) {
            if (String(ours[k]).toLowerCase() === top) {
                mine = true;
                break;
            }
        }

        if (!mine) {
            kept.push(rows[i]);
        }
    }

    return kept;
}

// The rows that belong to one disc.
function setRowsOf(rows, disc) {
    var mine = [];

    for (var i = 0; i < rows.length; i++) {
        if (rows[i].disc === disc) {
            mine.push(rows[i]);
        }
    }

    return mine;
}

