// ------------------------------------------------- checking the disc itself
//
// A disc built with checksums carries checksums.sha256 at its root, in
// sha256sum format, which is the same list a person could check by hand with
// sha256sum or Get-FileHash. This checks it without either. xniwo, 4 October:
// "Next to the mute music icon in the splash menu, an optional one click
// windows or linux sha256 verification might be useful for some."
//
// The disc, not a copy of it: this answers "is this disc still good", which
// is a different question from the set's own checking, and the one somebody
// asks with a disc in their hand years later.

// The list, read out of the text the disc carries. The declared count is
// kept to be CHECKED, not only read: a list that has lost its tail verifies
// the files it still mentions and reports every one of them right, which is
// the single way a checksum list can lie to you.
function sumsFrom(text) {
    var out = { rows: [], declared: -1 };
    var lines = String(text || "").split("\n");
    var i, line, star, said;

    for (i = 0; i < lines.length; i++) {
        line = lines[i];

        if (line.length > 0 && line.charAt(line.length - 1) === "\r") {
            line = line.substring(0, line.length - 1);
        }

        if (line.length === 0) {
            continue;
        }

        if (line.charAt(0) === "#") {
            said = line.match(/^#\s+(\d+)\s+files\b/);

            if (said) {
                out.declared = parseInt(said[1], 10);
            }

            continue;
        }

        // A hash is 64 characters and the star is sha256sum's mark for
        // binary mode, so anything shorter in front of " *" is not a row.
        star = line.indexOf(" *");

        if (star < 64) {
            continue;
        }

        out.rows.push({ hash: line.substring(0, star), path: line.substring(star + 2) });
    }

    return out;
}

// What is wrong with the list itself, or nothing when it can be relied on.
function sumsTrouble(sums) {
    if (sums.rows.length === 0) {
        return "This disc does not carry a checksum list, so there is nothing to check against.";
    }

    if (sums.declared >= 0 && sums.declared !== sums.rows.length) {
        return "The checksum list on this disc says it covers " + sums.declared
            + " files and lists " + sums.rows.length
            + ". It is damaged, so nothing it says about this disc can be relied on.";
    }

    return "";
}

// certutil prints the hash on a line of its own, with no spaces in it.
function hashOutOf(text) {
    var lines = String(text || "").split("\n");
    var i, line;

    for (i = 0; i < lines.length; i++) {
        line = lines[i];

        if (line.length > 0 && line.charAt(line.length - 1) === "\r") {
            line = line.substring(0, line.length - 1);
        }

        if (line.length >= 64 && line.indexOf(" ") < 0) {
            return line;
        }
    }

    return "";
}

// The SHA-256 of nothing at all, which every empty file has.
var THE_HASH_OF_AN_EMPTY_FILE = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

// Whether one file on the disc is what the list says it was, given how big
// it is now and what certutil printed for it.
//
// AN EMPTY FILE IS NEVER HANDED TO CERTUTIL. It refuses one outright,
// "-hashfile command FAILED: 0x800703ee (ERROR_FILE_INVALID)", so it printed
// no hash and every empty file on every disc was called wrong or missing.
// xniwo, discwright#98, 12 December 2026: an empty note.txt made a perfect
// disc say it was damaged. An empty file is right when the list says it was
// empty, and that needs no reading at all.
function aFileIsAsBurned(listed, bytes, certutilSaid) {
    var expected = String(listed || "").toLowerCase();

    if (bytes === 0) {
        return expected === THE_HASH_OF_AN_EMPTY_FILE;
    }

    var hash = hashOutOf(certutilSaid);

    return hash.length > 0 && hash.toLowerCase() === expected;
}

// Which file the check is on, because minutes of a still window is how
// somebody decides it has hung.
//
// THE PERCENTAGE LEADS. On 2026-11-10 the owner watched "Checking file 39 of
// 39" sit still for minutes: the last file was the second piece of a cut
// installer, hundreds of megabytes, and a count of files cannot move inside
// one. It read as stuck. The percentage is of the bytes, estimated inside a
// file the same way the copy's bar is, so it keeps moving to the end.
function checkStep(at, of, percent) {
    return "Checking the disc, " + (percent || 0) + "%: file " + at + " of " + of + " against what was burned.";
}

// How far the check is through the disc's bytes: exact for the files done,
// and the one being hashed estimated at rate, in bytes a second. Times are in
// milliseconds and handed in, so a test can hold the clock still.
//
// The rate used to be everything done so far over the time it took, which on
// a disc whose first files are tiny is the drive spinning up: 60 KB in a
// second and a half. The owner's Dead Space check sat at 0% through both of
// its big files that way. checkTheDisc now hands in rateFrom's answer, from
// files big enough to time, or the guess for a disc that size.
function checkPercent(done, all, rate, fileBegan, now) {
    return percentDone(done, Math.max(0, (now - fileBegan) / 1000), rate, all);
}

// The verdict, once every file has been looked at.
function checkVerdict(listed, bad) {
    if (bad.length === 0) {
        return listed + " files checked. Every one of them is byte for byte what was burned.";
    }

    return bad.length + " of " + listed + " files on this disc are wrong or missing:\n\n"
        + bad.join("\n")
        + "\n\nA disc that reads badly is usually scratched or was burned badly.";
}

// The check itself: one certutil at a time, the same way the set copies one
// file at a time, so the window stays answerable between files. Progress
// goes through saying and the verdict through done, because nothing in this
// file may touch a document.
function checkTheDisc(dir, sums, saying, done) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var shell = new ActiveXObject("WScript.Shell");
    var here = [];
    var gone = [];
    var i, full;

    var all = 0;
    var hashed = 0;
    var samples = [];
    var size;

    for (i = 0; i < sums.rows.length; i++) {
        full = onTheDisc(dir, sums.rows[i].path);

        if (files.FileExists(full)) {
            try {
                size = files.GetFile(full).Size;
            } catch (cannotSize) {
                size = 0;
            }

            all += size;
            here.push({ hash: sums.rows[i].hash, full: full, path: sums.rows[i].path, bytes: size });
        } else {
            gone.push(sums.rows[i].path);
        }
    }

    function howFar(fileBegan) {
        return checkPercent(hashed, all, rateFrom(samples, startingRateFor(all)), fileBegan, (new Date()).getTime());
    }

    var tmp = onTheDisc(
        shell.ExpandEnvironmentStrings("%TEMP%"),
        "dwcheck_" + (new Date()).getTime() + "_" + Math.floor(Math.random() * 1000000) + ".txt");

    function walk(at, bad) {
        if (at >= here.length) {
            try { if (files.FileExists(tmp)) { files.DeleteFile(tmp); } } catch (left) { }
            done(checkVerdict(sums.rows.length, bad.concat(gone)));
            return;
        }

        var fileBegan = (new Date()).getTime();

        saying(checkStep(at + 1, here.length, howFar(fileBegan)));

        // Nothing to read, and certutil would refuse it: see aFileIsAsBurned.
        if (here[at].bytes === 0) {
            if (!aFileIsAsBurned(here[at].hash, 0, "")) {
                bad.push(here[at].path);
            }

            walk(at + 1, bad);
            return;
        }

        waitForJob(
            startAJob("certutil -hashfile " + setQuote(here[at].full) + " SHA256 > " + setQuote(tmp)),
            function () {
                hashed += here[at].bytes;
                samples.push({ bytes: here[at].bytes, seconds: ((new Date()).getTime() - fileBegan) / 1000 });
                var said = "";
                var reading;

                try {
                    reading = files.OpenTextFile(tmp, 1);
                    said = reading.ReadAll();
                    reading.Close();
                } catch (unreadable) {
                    said = "";
                }

                if (!aFileIsAsBurned(here[at].hash, here[at].bytes, said)) {
                    bad.push(here[at].path);
                }

                walk(at + 1, bad);
            },
            function () {
                saying(checkStep(at + 1, here.length, howFar(fileBegan)));
            });
    }

    walk(0, []);
}

