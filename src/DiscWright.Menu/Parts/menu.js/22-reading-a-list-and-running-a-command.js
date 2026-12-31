// ------------------------------------------------- reading a list off the disc
//
// checksums.sha256 and Disc set.txt are written in UTF-8, as sha256sum and
// every other tool expects, and FileSystemObject reads a text file in the
// machine's ANSI codepage. Every name past ASCII came back as mojibake and
// was looked for under that name: xniwo's extras with a fullwidth bar, colon
// and plus were "wrong or missing" on a disc that was perfect, and the check
// printed each of those characters as three letters of junk (discwright#98,
// 15 November). A set copied
// off its discs read its own list the same way. ADODB.Stream reads UTF-8 on
// every Windows this disc can reach.
// Throws when the file cannot be read, as OpenTextFile did, so every caller
// keeps the answer it already gave to an unreadable list.
function readUtf8(path) {
    var stream = new ActiveXObject("ADODB.Stream");
    var text;

    try {
        stream.Type = 2;
        stream.Charset = "utf-8";
        stream.Open();
        stream.LoadFromFile(path);
        text = String(stream.ReadText());
    } finally {
        try { stream.Close(); } catch (alreadyShut) { }
    }

    return text;
}

// ------------------------------------------------- running a command and waiting

var setJobNumber = 0;

// Starts a command with no window and nothing listening to it, and hands
// back a flag file to watch for.
//
// Not Exec, which shows a console on top of the menu and gives the child a
// pipe nobody reads: robocopy fills the pipe with its running percentage and
// then blocks for ever, measured at five minutes of a copy that had finished
// 692 MB in. Run with window style 0 is hidden and has no pipes. What it
// does not hand back is anything to poll, so the command writes its exit
// code into a small file when it is finished, and that file is what gets
// polled. Written under another name and renamed into place, because a
// redirection creates its file the instant it opens it and a poll landing
// in that window read a refused, empty flag as a failure.
function startAJob(command) {
    var shell = new ActiveXObject("WScript.Shell");
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var flag = onTheDisc(
        shell.ExpandEnvironmentStrings("%TEMP%"),
        "dwjob" + (++setJobNumber) + "_" + (new Date()).getTime() + "_" + Math.floor(Math.random() * 1000000) + ".done");

    try { if (files.FileExists(flag)) { files.DeleteFile(flag); } } catch (stale) { }
    try { if (files.FileExists(flag + ".part")) { files.DeleteFile(flag + ".part"); } } catch (stalePart) { }

    // Wrapped in brackets before the ampersand, or a command with an operator
    // of its own takes the echo with it. call is what makes the exit code
    // survive being read on the same line it was set.
    shell.Run(
        "cmd /c (" + command + ") & call echo %^errorlevel%> " + setQuote(flag + ".part")
            + " & move /y " + setQuote(flag + ".part") + " " + setQuote(flag),
        0,
        false);

    return { flag: flag };
}

// How long what a command said may be held by something else before it is
// given up, in milliseconds.
var A_RESULT_MAY_BE_HELD = 10000;

// Finished, rather than merely present: the rename is what says so, and a
// size of nothing is the one case the rename cannot speak for.
//
// And only once it can be read. Windows, or what guards it, now and then holds
// a file that was only just made, and one not read was taken for a failure: a
// file copied whole was said not to copy, and the disc to be scratched. 21 of
// 1,340 copies on a busy machine, 31 December 2026. So it is asked for again
// at the next look, and what was read is kept for jobCode.
function jobIsDone(job) {
    var files, reading, now;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FileExists(job.flag) || !(files.GetFile(job.flag).Size > 0)) {
            return false;
        }
    } catch (cannotTell) {
        return false;
    }

    try {
        reading = files.OpenTextFile(job.flag, 1);
        job.said = reading.ReadAll();
        reading.Close();

        return true;
    } catch (heldBySomethingElse) {
        now = (new Date()).getTime();
        job.heldSince = job.heldSince || now;

        return now - job.heldSince >= A_RESULT_MAY_BE_HELD;
    }
}

// What the command said on its way out, and then the flag is gone. Anything
// unreadable counts as a failure rather than as a nought, because the one
// thing worse than a copy that failed is a copy that failed quietly.
function jobCode(job) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var code = 8;
    var reading, said, number;

    try {
        said = job.said;

        if (said === undefined) {
            reading = files.OpenTextFile(job.flag, 1);
            said = reading.ReadAll();
            reading.Close();
        }

        number = parseInt(said, 10);

        if (!isNaN(number)) {
            code = number;
        }
    } catch (unreadable) {
        code = 8;
    }

    try { files.DeleteFile(job.flag); } catch (gone) { }
    try { if (files.FileExists(job.flag + ".part")) { files.DeleteFile(job.flag + ".part"); } } catch (gonePart) { }

    return code;
}

// How many bytes the program a job started has read so far, or -1 when that
// cannot be told.
//
// Nothing on a disc can see inside a copy that is happening, which is why the
// bar used to be an estimate: robocopy sizes the destination to its full
// length the moment it starts and holds its own percentages back until it
// ends when its output goes to a file. But Windows counts the bytes every
// process reads, and WMI will say how many. Measured on the test machine on
// 2026-11-12: a 400 MB robocopy read 65, 129, 194, 258, 322 and 386 MB at
// one second apart. certutil reads its file through a mapping that the count
// does not see, so the check cannot do this and stays an estimate.
//
// A job is started through cmd with no handle on it, so the program is found
// by its parent: the one cmd whose command line names this job's flag file,
// and its child of that name. Found once and remembered on the job. Any
// failure at all, WMI missing or refused or the program already gone, is -1,
// and the caller goes on estimating.
function bytesReadSoFar(job, program) {
    try {
        // Through wmiFor, never GetObject, which the menu's engine does not
        // have: see wmiFor.
        var wmi = wmiFor("cimv2");
        var name, parents, children, found;

        if (!job.reader) {
            name = String(job.flag).split(BACKSLASH).join("/").split("/").pop();
            parents = new Enumerator(wmi.ExecQuery(
                "SELECT ProcessId FROM Win32_Process WHERE Name = 'cmd.exe' AND CommandLine LIKE '%" + name + "%'"));

            for (; !parents.atEnd() && !job.reader; parents.moveNext()) {
                children = new Enumerator(wmi.ExecQuery(
                    "SELECT ProcessId FROM Win32_Process WHERE ParentProcessId = " + parents.item().ProcessId
                        + " AND Name = '" + program + "'"));

                if (!children.atEnd()) {
                    job.reader = children.item().ProcessId;
                }
            }

            if (!job.reader) {
                return -1;
            }
        }

        found = new Enumerator(wmi.ExecQuery(
            "SELECT ReadTransferCount FROM Win32_Process WHERE ProcessId = " + job.reader));

        return found.atEnd() ? -1 : Number(found.item().ReadTransferCount);
    } catch (cannotTell) {
        return -1;
    }
}

// Looks at whatever disc is in the drive without the window waiting for it.
//
// While a set waits for its next disc, the menu asks every second and a half
// which disc is in, by reading the set file at the top of it. Read from the
// page, that read is the window's own: a disc just pushed in spins up for
// seconds before Windows answers, and the window is frozen until it does. On
// the owner's laptop, on 2026-11-12, the menu went "Not responding" for a
// moment when disc 2 of his Dead Space set went in.
//
// So the read is a job, like every copy: cmd copies the set file into the
// temp folder, and the window only ever reads that copy, off the hard drive,
// once the job is done. A drive taking its time holds the job, never the
// window. Hands back {job, copy} for whatTheLookFound.
function lookAtTheDisc(discRoot) {
    var shell = new ActiveXObject("WScript.Shell");
    var copy = onTheDisc(
        shell.ExpandEnvironmentStrings("%TEMP%"),
        "dwlook_" + (new Date()).getTime() + "_" + Math.floor(Math.random() * 1000000) + ".txt");

    return {
        job: startAJob("copy /y " + setQuote(onTheDisc(discRoot, "Disc set.txt")) + " " + setQuote(copy) + " >nul"),
        copy: copy
    };
}

// What a look found: the set file's text, or nothing when there was no disc,
// no set file on it or no copy. Only asked once the job is done, and it
// tidies up after itself, the copy and the job's flag both.
//
// Read as UTF-8 like every other reading of the set file, although nothing
// here can tell: all that is asked of this text is its "disc N of M" line,
// which is ASCII however the rest is read. Putting the old reader back is a
// fault no test can see, and it is left that way on purpose rather than read
// one way here and another everywhere else.
function whatTheLookFound(look) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var text = "";

    jobCode(look.job);

    try {
        if (files.FileExists(look.copy)) {
            text = readUtf8(look.copy);
        }
    } catch (unreadable) {
        text = "";
    }

    try { if (files.FileExists(look.copy)) { files.DeleteFile(look.copy, true); } } catch (left) { }

    return text;
}

// Waits for a job the way everything in here waits: on a timer where there
// is a window to keep alive, and in place where there is not. A window whose
// script is sitting in a blocking call cannot redraw and cannot see a disc
// being swapped, and on a real restore mshta answered a blocking copy with
// "Stop running this script?", which somebody reading it presses Yes to.
//
// meanwhile, when given, is called on every look that finds the job still
// running, so that something can be said while one long file works: the
// disc check's percentage moves inside a file because of it.
function waitForJob(job, after, meanwhile) {
    if (jobIsDone(job)) {
        after(jobCode(job));
        return;
    }

    if (typeof window !== "undefined" && window.setTimeout) {
        // A look that answers false has ended the job itself, and nothing
        // will ever finish it: the waiting ends with it, and after is never
        // called. Stop, since 2.0.6.
        if (meanwhile && meanwhile() === false) {
            return;
        }

        window.setTimeout(function () { waitForJob(job, after, meanwhile); }, 400);
        return;
    }

    // No window means cscript, which means a test. A test that waits for
    // ever on a job that never finishes is worse than one that fails, so
    // this one gives up after five minutes and says the job failed.
    var until = (new Date()).getTime() + 5 * 60 * 1000;

    while (!jobIsDone(job)) {
        if ((new Date()).getTime() > until) {
            after(8);
            return;
        }

        WScript.Sleep(50);
    }

    after(jobCode(job));
}

