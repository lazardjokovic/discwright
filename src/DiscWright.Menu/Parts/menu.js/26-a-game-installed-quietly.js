
// ===========================================================================
// A game installed quietly.
//
// Pressing Install used to open GOG's installer in front of the menu: Windows'
// question, a language box, a licence to tick, a bar under an advert, and a
// window that waited for Exit. Five clicks and three windows, none of them the
// disc's. The owner asked on 17 December 2026 for what a game on a disc did
// back in the day: say where it goes, watch one bar, play.
//
// GOG's installers have a mode that says and asks nothing. Measured on the
// test machine on 16 December 2026, 20 installs of 7 games: the same files and
// the same registry entry as clicking through. What that mode leaves out is
// what this part puts back, because nobody else will: where the game goes,
// whether there is room, how far it has got, and why it failed when it did.
//
// Only the deciding is here. The page asks Windows and draws.
// ===========================================================================

// What makes a GOG installer say nothing and ask nothing. /SILENT, the milder
// one, still opens GOG's window with its advert: measured.
var QUIET_SWITCHES = "/VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART";

// How much of the bar the reading gets. What comes after it, the installer's
// own last steps and the shortcuts, reads next to nothing and took 5 to 25
// seconds on every run, so the bar waits there and the line says so.
var QUIET_READING_ENDS_AT = 95;

// How much the installer's programs have to have read before the install
// counts as begun. Below it nothing has been unpacked: Windows' question is
// still up, or was answered No. Measured, an installer that was refused had
// read under 1 MB, and one that got going passed this within seconds.
var QUIET_BEGUN_AT = 4194304;

// Where games go on a machine that has never been told: where GOG's own
// installer would put them.
var WHERE_GAMES_GO_UNASKED = "C:" + BACKSLASH + "GOG Games";

// Whether this game's Install can be the quiet one. DiscWright says so when
// it makes the disc, for an installer it knows to be GOG's: a switch handed
// to some other program's setup means whatever that program takes it to mean.
//
// Not a second time for a game whose quiet install has already failed while
// this menu was open. Then it is GOG's own window, which can say what is
// wrong in its own words, and the person is not sent round the same failure.
function installsQuietly(game) {
    return !!game && !!game.runs && String(game.runs).length > 0 && game.quiet === 1 && !game.quietFailed;
}

// The whole command: the installer, the switches, and the folder it is told
// to use. Always told, because left alone a quiet install goes wherever the
// last GOG install on the machine went, and nobody would have been shown it.
function theQuietCommand(run, folder) {
    return setQuote(run) + " " + QUIET_SWITCHES + " /DIR=" + setQuote(folder);
}

// The numbered parts a quiet installer cannot run without, as paths beside
// it. GOG names them after the installer: setup_x.exe has setup_x-1.bin and
// onward. howMany is what the disc was told when it was made.
function thePartsOfAQuietInstaller(run, howMany) {
    var stem = String(run).replace(/\.exe$/i, ""), parts = [], n;

    for (n = 1; n <= (Number(howMany) || 0); n++) {
        parts.push(stem + "-" + n + ".bin");
    }

    return parts;
}

// Why a quiet installer is not started, in words, or nothing when it can be.
//
// Looked for before anything runs, because with a part out of reach GOG's
// installer does not fail. Measured on 17 December 2026 with the second part
// of two taken away: told to say nothing, it still opened a box of its own
// in the first second, "Installer needs the next part (.BIN) file", and
// waited on it for fifteen minutes with nothing installed. exists answers
// for one path.
//
// And not while the same installer is already running, which running
// answers for a program's name. Seen through a real menu on 19 December
// 2026: a menu was closed just as it started Hollow Knight's installer, the
// disc's menu was opened again and Install pressed, and the second
// installer, told to say nothing, put up a box of GOG's, "Hollow Knight
// setup is already running", and waited on it for ever with the menu at
// "Nearly done". The first one was installing the game all the while.
function whyAQuietInstallerCannotStart(name, run, howMany, exists, running) {
    var parts = thePartsOfAQuietInstaller(run, howMany), n;

    if (!exists(run)) {
        return "That file is not where the menu expected it: " + run;
    }

    if (running && running(String(run).split(BACKSLASH).pop())) {
        return name + " is already being installed. Wait for that to finish, and press this again only if it is still wanted.";
    }

    for (n = 0; n < parts.length; n++) {
        if (!exists(parts[n])) {
            return name + " cannot be installed from this disc. Part " + (n + 1) + " of " + parts.length
                + " of its installer is not on it: " + parts[n].split(BACKSLASH).pop();
        }
    }

    return "";
}

// The folder games go in when nobody has picked one on this page: the first
// of the folders GOG's installers keep in the registry that can still take a
// game, which is where this person's other GOG games are, and failing that
// C:\GOG Games.
//
// kept is those folders, and canTake answers for one of them. Asked, because
// the installers keep the folder of an install that failed too: measured, it
// was a drive that had since been taken away.
function whereGamesGo(picked, kept, canTake) {
    var n, folder;

    if (picked && String(picked).length > 0) {
        return withoutTheLastSlash(picked);
    }

    for (n = 0; kept && n < kept.length; n++) {
        folder = withoutTheLastSlash(kept[n] || "");

        if (folder.length > 0 && canTake(folder)) {
            return folder;
        }
    }

    return WHERE_GAMES_GO_UNASKED;
}

function withoutTheLastSlash(folder) {
    return String(folder).replace(/[\\\/]+$/, "");
}

// The folder of games somebody meant by what they picked. A folder named
// after the game is made inside it, so somebody who picked the game's own
// folder meant that folder, and not one of the same name inside it.
function theFolderOfGamesPicked(picked, name) {
    var folder = withoutTheLastSlash(picked);
    var own = BACKSLASH + folderNameFor(name);

    if (folder.length > own.length && folder.toLowerCase().slice(-own.length) === own.toLowerCase()) {
        return folder.slice(0, folder.length - own.length);
    }

    return folder;
}

// Where this game goes: its own folder inside the folder of games.
function whereAGameGoes(folderOfGames, name) {
    return withoutTheLastSlash(folderOfGames) + BACKSLASH + folderNameFor(name);
}

// Why a game cannot go on a drive, in words, or nothing when it can. The
// quiet installer checks none of this. Measured: a drive that is not there
// ends it in three seconds with a number and no window.
//
// drive is the letter and colon the folder begins with, or nothing when it
// begins with neither. kind is Windows' number for the drive, 4 a disc drive.
function whyAGameCannotGoThere(drive, exists, kind, ready) {
    var letter = String(drive || "").toUpperCase();

    if (!/^[A-Z]:$/.test(letter)) {
        return "That is not a folder on a drive of this PC.";
    }

    if (!exists) {
        return "There is no drive " + letter + " on this PC.";
    }

    if (kind === 4) {
        return "Drive " + letter + " is a disc drive, and a game cannot be installed onto a disc.";
    }

    if (!ready) {
        return "Drive " + letter + " is not ready.";
    }

    return "";
}

// The page before a quiet install: where the game goes and whether it fits.
//
// needBytes is what the game takes once installed, when the disc knows, and
// nothing when it does not. An installer's size does not give it away:
// measured, a game was between 1 and 4.3 times its installer. So a disc that
// does not know refuses only what is certain, a drive smaller than the
// installer itself. free is -1 when it cannot be told, and whyNot is
// whyAGameCannotGoThere's answer.
//
// Returns {headline, says, go, note, short}, as a set's page does, so the
// page draws both the same way.
function aQuietInstallPageSays(name, folder, needBytes, installerBytes, free, whyNot) {
    var least = needBytes > 0 ? needBytes : installerBytes;
    var short = !whyNot && free >= 0 && least > 0 && free < least;
    var says = "It goes in " + folder + ".";

    if (whyNot) {
        says += " " + whyNot + " Change folder picks another place.";
    } else if (short) {
        says += " That drive has " + bytesInWords(free) + " free and "
            + (needBytes > 0 ? "the game needs " : "the installer alone is ") + bytesInWords(least)
            + ". Change folder picks another place.";
    } else if (needBytes > 0) {
        says += " It needs " + bytesInWords(needBytes)
            + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    }

    return {
        headline: "Install",
        says: says,
        go: "Install",

        // GOG's window makes a person tick this before Install works. The
        // quiet mode never shows it, so it is said here, once and short.
        note: whyNot || short ? "" : "Installing accepts the game's licence, EULA.txt in its folder.",
        short: !!whyNot || short
    };
}

// How far a quiet install is, out of a hundred, or -1 when the disc does not
// know how much this installer reads.
//
// A quiet installer tells nobody anything, but Windows counts what every
// program has read. reads is how much this kind of installer reads for each
// byte of itself, in hundredths: measured, 290 for GOG's current kind and 120
// for the older one. Never past where the reading ends, and never backwards.
function howFarAQuietInstallIs(read, installerBytes, reads, before) {
    var percent;

    if (!(reads > 0) || !(installerBytes > 0)) {
        return -1;
    }

    percent = Math.floor(QUIET_READING_ENDS_AT * read / (reads / 100 * installerBytes));
    percent = Math.max(0, Math.min(QUIET_READING_ENDS_AT, percent));

    return before > percent ? before : percent;
}

// How far along a quiet install has to be before a time is put on the rest,
// in hundredths of all it will read, and over how many looks back its speed
// is taken.
//
// Seen through a real menu on 18 December 2026, Alan Wake from a disc's
// folder: for its first minute an installer reads a few megabytes while it
// unpacks itself, and the line under the bar said "About 4997 minutes left",
// then 1305, then 188, then 52. From four hundredths on, the same run said
// between 9 and 25 for what was 13. Over 16 looks it still went from 10 to
// 21 and back inside a minute, so the speed is taken over more of them.
var QUIET_TIME_LEFT_FROM = 4;
var QUIET_TIME_LEFT_OVER = 45;

// And how far the reading has to be, in hundredths, before a look counts
// for its speed, and how many such looks it takes.
//
// Seen on the owner's PC and the test machine, 23 December 2026: the looks
// while Windows' question was open, with nothing read, counted as slow
// reading, and Hollow Knight with a minute and a half to go said "About 12
// minutes left".
var QUIET_READING_BEGINS_AT = 1;
var QUIET_TIME_LEFT_AFTER = 10;

// How long is left, in words, or nothing while it cannot be told. From how
// fast the installer has read over the last looks, each {at, read}, at in
// thousandths of a second.
function howLongAQuietInstallHasLeft(samples, installerBytes, reads) {
    var from, first, last, rate, left, minutes, all;

    if (!samples || samples.length < 20 || !(reads > 0) || !(installerBytes > 0)) {
        return "";
    }

    all = reads / 100 * installerBytes;
    last = samples[samples.length - 1];

    if (last.read < all * QUIET_TIME_LEFT_FROM / 100) {
        return "";
    }

    from = Math.max(0, samples.length - QUIET_TIME_LEFT_OVER);

    while (from < samples.length && samples[from].read < all * QUIET_READING_BEGINS_AT / 100) {
        from++;
    }

    if (samples.length - from <= QUIET_TIME_LEFT_AFTER) {
        return "";
    }

    first = samples[from];
    rate = (last.read - first.read) / Math.max(1, (last.at - first.at) / 1000);

    if (rate <= 0) {
        return "";
    }

    left = (all - last.read) / rate;

    if (left < 50) {
        return "Less than a minute left.";
    }

    minutes = Math.round(left / 60);

    // A game of 60 GB from a disc is hours, and "About 166 minutes" is a sum
    // left for the reader to do.
    if (minutes >= 90) {
        return "About " + Math.round(minutes / 60) + " hours left.";
    }

    return "About " + minutes + (minutes === 1 ? " minute" : " minutes") + " left.";
}

// Whether the reading has all but stood still: under a megabyte over the
// last five looks, each {at, read}.
//
// Not "nothing at all". Seen through a real menu on 18 December 2026, at the
// end of Alan Wake: with the reading over and the line at "Nearly done", the
// installer read another 40 bytes at its last steps. That counted as moving,
// so the bar went back from the end to 91% and the line said "About 79
// minutes left", for the six seconds until the game was there.
function aQuietInstallHasStalled(samples) {
    return !!samples && samples.length > 5
        && samples[samples.length - 1].read - samples[samples.length - 5].read < 1048576;
}

// How many looks the reading has to stand still before that alone is taken
// for its end, and how few looks the rest must be worth for a short stop to
// be taken for it.
var QUIET_STOOD_STILL_FOR = 20;
var QUIET_THE_REST_IS_SHORT_UNDER = 60;

// Whether the reading of a quiet install is over, so that what is left is
// the installer's last steps: it has stalled, and either next to nothing was
// left to read or it has stood still for a good while. samples are the
// looks, each {at, read}.
//
// Seen through a real menu on 20 December 2026, Metro Exodus, 64 GB of
// installer, twice: an installer stops reading for a few seconds now and
// then, in the middle of its work. Any stall past three quarters was taken
// for the end, so the line said "Nearly done" with 27 GB still to read, and
// stood there for eight minutes, then nine. On a small game the same stop
// comes seconds from the end and nobody could tell.
//
// Counted in looks and not by the clock: a look is a second or a little
// more, and the answer must not turn on how busy the machine is. A disc that
// does not know how much this installer reads has nothing left by this sum,
// so any stall is its end, as it always was: its bar claims no figure that
// could be wrong.
function theReadingOfAQuietInstallIsOver(samples, installerBytes, reads) {
    var last, first, looks, perLook;

    if (!aQuietInstallHasStalled(samples)) {
        return false;
    }

    last = samples[samples.length - 1];

    if (samples.length > QUIET_STOOD_STILL_FOR
            && last.read - samples[samples.length - QUIET_STOOD_STILL_FOR].read < 1048576) {
        return true;
    }

    looks = Math.min(samples.length - 1, QUIET_TIME_LEFT_OVER);
    first = samples[samples.length - 1 - looks];
    perLook = (last.read - first.read) / looks;

    return !(perLook > 0)
        || (reads / 100 * installerBytes - last.read) / perLook < QUIET_THE_REST_IS_SHORT_UNDER;
}

// The line under the bar and where the bar stands, as {bar, says}. bar is a
// number out of a hundred, or -1 for a bar that only shows something is
// going on.
//
// Three stretches have nothing to count. Before the installer's working
// program exists, Windows is reading the whole installer off the disc to see
// who signed it: 1.2 GB off a real DVD took a minute and three quarters, on
// 23 December 2026. While Windows asks its question, nothing happens at all.
// And at the end the reading is over and the installer's last steps are not.
//
// workers is how many of the installer's working programs are running, read
// what they have read between them, percent howFarAQuietInstallIs's answer,
// and stalled whether the reading is over, theReadingOfAQuietInstallIsOver's
// answer.
function whatAQuietInstallSays(name, workers, read, percent, stalled, timeLeft) {
    if (workers === 0 && read < 1048576) {
        return { bar: 0, says: "Starting. Windows checks the installer first, which can take a few minutes from a disc." };
    }

    if (workers < 2 && read < QUIET_BEGUN_AT) {
        return { bar: 0, says: "Windows asks whether the installer may make changes. Installing starts when you say Yes." };
    }

    if (percent < 0) {
        return { bar: -1, says: "Installing " + name + "." };
    }

    if (percent >= QUIET_READING_ENDS_AT || (stalled && percent > 75)) {
        return { bar: Math.max(percent, QUIET_READING_ENDS_AT), says: "Installing " + name + ". Nearly done." };
    }

    return {
        bar: percent,
        says: "Installing " + name + ". " + percent + "%." + (timeLeft ? " " + timeLeft : "")
    };
}

// How far a quiet install is kept as being once something has been drawn:
// never behind what was drawn. percent is what was kept, and drawn what
// whatAQuietInstallSays just answered.
//
// Seen through a real menu on 18 December 2026, on Hollow Knight: the
// installer stopped reading for five seconds at 91%, the line said "Nearly
// done" with the bar at its end, the reading went on, and the line went
// back to "92%" with the bar behind where it had been. What has been said
// is not taken back.
function howFarAQuietInstallIsKept(percent, drawn) {
    return drawn && drawn.bar > percent ? drawn.bar : percent;
}

// What a quiet install left, as {installed, says}.
//
// By the registry and never by the number the installer left: GOG's current
// installers fault at the very end of every quiet install, after the game is
// whole and registered, and leave a crash's number behind. Measured, 19 times
// of 19, and the game was the same game. The number is good only for saying
// why a game is not there, and not even that alone: see below.
//
// read is what the installer's programs had read when it ended, and remains
// what became of the folder after an install that broke: "removed", "there",
// "whole" when the game is there and only was not recognised, or nothing when
// it had put nothing anywhere. discOut is whether the installer's own file is
// out of reach now, which on a disc means that the disc is out of the drive.
function whatAQuietInstallLeft(name, installed, code, folder, read, remains, discOut) {
    if (installed) {
        return { installed: true, says: name + " is installed in " + folder + ". Play starts it." };
    }

    // Said before anything is made of the number: a disc taken out part way
    // was a stopped installer, and sent somebody to GOG's own window for a
    // reason that window does not know either.
    if (discOut && remains !== "whole") {
        return {
            installed: false,
            says: name + " was not installed, because the disc was taken out."
                + (remains === "removed" ? " What had been copied was removed."
                    : remains === "there" ? " What was copied is still in " + folder + "."
                    : "")
                + " Put the disc back in, and Install tries again."
        };
    }

    if (aQuietInstallNeverBegan(code, read)) {
        return {
            installed: false,
            says: name + " was not installed, because the installer was not allowed to start or was cancelled. Install tries again."
        };
    }

    if (remains === "whole") {
        return {
            installed: false,
            says: name + " is in " + folder + ", but the menu cannot find it among the games on this PC. Start it from that folder."
        };
    }

    return {
        installed: false,
        says: name + " was not installed."
            + (read >= QUIET_BEGUN_AT
                ? " The installer stopped part way"
                    + (remains === "removed" ? ", and what it had copied was removed."
                        : remains === "there" ? ", and what it had copied is still in " + folder + "."
                        : ".")
                : "")
            + " Install opens GOG's own installer, which says more."
    };
}

// Whether a quiet install that left no game never got going: somebody said
// No to Windows' question, or it could not start.
//
// Inno Setup's number does not say so alone. Its list has 1 for could not
// start and 2 and 5 for cancelled, and No to Windows' question is one of
// those. But 5 is also what an install that broke leaves. Measured on 17
// December 2026 with a megabyte of an installer's second part damaged, as a
// scratch does: five minutes in, with 7 GB copied, it stopped without a
// word and left 5. What it had read by then tells the two apart.
function aQuietInstallNeverBegan(code, read) {
    return (code === 1 || code === 2 || code === 5) && !(read >= QUIET_BEGUN_AT);
}

// Whether the next Install is GOG's own window. After a failure that was not
// somebody saying No: the same quiet try would fail the same way and say as
// little, and GOG's window explains itself. Not after a disc taken out: the
// same try is the right one once it is back.
function aQuietInstallFailedForGood(installed, code, read, discOut) {
    return !installed && !discOut && !aQuietInstallNeverBegan(code, read);
}

// What is done with the folder the game was going in, after a quiet install
// that broke: "nothing" when there is none, "remove", or "leave".
//
// GOG's installer takes back what it did when it gives up, and does not
// manage it: measured, the same damaged part left 184 files and 7 GB, no
// uninstaller and no entry in Windows' list of programs, so nothing on the
// machine would ever offer to take them away. The menu does it then, and
// only when it saw for itself, before it started the installer, that the
// folder was not there: then everything in it is what this install put
// there. A folder that was there already is somebody's, whatever is in it,
// and so is anything that is not a folder inside a drive.
//
// "keep" is a game that is whole and was not recognised: its uninstaller is
// there, which GOG's installer writes when it has got to the end and the
// broken one above never had. The menu finds a game by its name, and a name
// GOG writes another way, or a Windows that does not answer just then, was
// taken for an install that broke, and the whole game was deleted. Found by
// reading, 23 December 2026.
function whatIsDoneWithWhatABrokenInstallLeft(folder, wasThereBefore, isThereNow, hasItsUninstaller) {
    var inside = withoutTheLastSlash(String(folder || ""));

    if (!isThereNow) {
        return "nothing";
    }

    if (wasThereBefore || !/^[A-Za-z]:\\[^\\]/.test(inside)) {
        return "leave";
    }

    if (hasItsUninstaller) {
        return "keep";
    }

    return "remove";
}

// What Exit says while something is at work out of sight, in place of
// leaving: work is "install", "update" or "uninstall". An installer
// nobody can see would be left running with nothing on screen to say so, and
// stopping one part way leaves half a game: measured, 1.6 GB of it.
//
// Only a game's installer was asked about until 23 December 2026. Exit in
// the middle of an update left the patch at work and never started the ones
// after it, and in the middle of a folder of files left half a game with
// nothing to say so.
function whyTheMenuStays(work, name) {
    return name + " is still " + (work === "update" ? "being updated" : work === "uninstall" ? "being uninstalled" : "installing")
        + ". The menu stays until it is done.";
}

// ---------------------------------------------------------------------------
// What is asked of Windows for it. Each on its own and small, so that a test
// can stand in for the machine and everything above stays plain arithmetic.
// ---------------------------------------------------------------------------

// What the drive a folder is on is to a game going there, as
// {drive, exists, kind, ready, free}: free is -1 when it cannot be told.
function whatTheDriveOfAFolderIs(folder) {
    var is = { drive: "", exists: false, kind: 0, ready: false, free: -1 };
    var files, drive;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        is.drive = String(files.GetDriveName(folder));

        if (!/^[A-Za-z]:$/.test(is.drive) || !files.DriveExists(is.drive)) {
            return is;
        }

        is.exists = true;
        drive = files.GetDrive(is.drive);
        is.kind = Number(drive.DriveType);
        is.ready = !!drive.IsReady;

        if (is.ready) {
            is.free = Number(drive.FreeSpace);
        }
    } catch (cannotTell) {
    }

    return is;
}

// Whether a game can go on the drive a folder is on at all, whatever the
// room: the question whereGamesGo asks of a folder GOG's installers kept.
function aGameCanGoOnTheDriveOf(folder) {
    var is = whatTheDriveOfAFolderIs(folder);

    return whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready) === "";
}

// The folders GOG's installers keep for themselves in the registry: where
// the last game went, which is where this person's other GOG games are.
function theFoldersGogKeeps() {
    var keys = [
        "HKLM" + BACKSLASH + "SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "DefaultPackPath",
        "HKLM" + BACKSLASH + "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "DefaultPackPath"
    ];
    var kept = [];
    var shell, n;

    try {
        shell = new ActiveXObject("WScript.Shell");
    } catch (noShell) {
        return kept;
    }

    for (n = 0; n < keys.length; n++) {
        try {
            kept.push(String(shell.RegRead(keys[n])));
        } catch (notThere) {
        }
    }

    return kept;
}

// What the installer's programs are doing, as {workers, read}. There are two
// of them, the one on the disc and the one it unpacks to do the work, named
// alike but for the ending. Asked for by name as the menu already asks,
// because the one doing the work was started with administrator rights and
// is nobody's child that this page could hold on to. Measured: a menu without
// those rights can still read what such a program has read.
function whatAQuietInstallerIsDoing(exeName) {
    var doing = { workers: 0, read: 0 };
    var worker = String(exeName).replace(/\.exe$/i, "") + ".tmp";
    var found;

    try {
        found = new Enumerator(wmiFor("cimv2").ExecQuery(
            "SELECT Name, ReadTransferCount FROM Win32_Process WHERE Name = '"
                + String(exeName).replace(/'/g, "''") + "' OR Name = '" + worker.replace(/'/g, "''") + "'"));

        for (; !found.atEnd(); found.moveNext()) {
            if (String(found.item().Name).toLowerCase() === worker.toLowerCase()) {
                doing.workers++;
            }

            doing.read += Number(found.item().ReadTransferCount) || 0;
        }
    } catch (cannotAsk) {
    }

    return doing;
}
