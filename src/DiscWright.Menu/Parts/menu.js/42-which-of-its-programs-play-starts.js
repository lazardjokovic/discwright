
// ===========================================================================
// Which of its programs Play starts.
//
// Some downloads are two games: Stronghold Crusader is itself and Extreme,
// Return to Castle Wolfenstein is one program to play alone and one to play
// with others. GOG writes one of them down in the registry as the game, and
// that is the one Play started, so the other could be reached from the
// Start menu and never from the disc.
//
// What GOG does write down is a small file in the game's folder,
// goggame-<number>.info, which names everything that can be started. It is
// read here a character at a time and never run: see whatAFileSays.
//
// What is here decides. Asking is in menu.hta.template under the same name.

// The most programs that are asked about. No game measured has more than
// four, and a file that names hundreds is not a game's.
var MOST_PROGRAMS_ASKED_ABOUT = 20;

// The programs one of those files names that are the game itself, each
// {name, run, from, args, first}. Not its settings program, which GOG calls
// a tool, nor its manual, a page on the web, or anything GOG hides.
//
// Some say nothing of what they are. Stronghold Crusader HD's second game is
// one, and so is The Witcher's "[Safe Mode]", which is the same program as
// the game started another way. So one with no kind counts when it is a
// program nothing else in the file starts, and is not called a setting.
function theProgramsItNames(said) {
    var tasks = said && said.playTasks instanceof Array ? said.playTasks : [];
    var found = [], at, task, kind, name;

    for (at = 0; at < tasks.length; at++) {
        task = tasks[at] || {};
        kind = String(task.category || "").toLowerCase();

        if (task.type !== "FileTask" || task.isHidden === true
                || (kind !== "game" && kind !== "launcher" && !isAGameWithNoKind(tasks, at))) {
            continue;
        }

        // The game itself may be named by the file and not by its program:
        // Return to Castle Wolfenstein's is.
        name = task.name || (task.isPrimary === true ? said.name : "");

        // Inside the game's folder, and nowhere else: the file is only a
        // file, and somebody else may have put it there.
        if (!isInsideItsFolder(task.path) || !name || (task.workingDir && !isInsideItsFolder(task.workingDir))) {
            continue;
        }

        found.push({
            name: String(name),
            run: withBackslashes(task.path),
            from: withBackslashes(task.workingDir),
            args: task["arguments"] ? String(task["arguments"]) : "",
            first: task.isPrimary === true
        });
    }

    return found;
}

// Whether a task of no kind is a game of its own.
function isAGameWithNoKind(tasks, which) {
    var task = tasks[which] || {}, run = withBackslashes(task.path).toLowerCase(), at;

    if (task.category || !/\.(exe|com|bat|cmd)$/.test(run)) {
        return false;
    }

    if (task.isPrimary === true) {
        return true;
    }

    for (at = 0; at < tasks.length; at++) {
        if (at !== which && tasks[at] && withBackslashes(tasks[at].path).toLowerCase() === run) {
            return false;
        }
    }

    return !/(set ?up|setting|config|option|safe mode|uninstall|editor|server|manual|read ?me)/i.test(String(task.name || "") + " " + run);
}

function withBackslashes(path) {
    return String(path || "").replace(/\//g, BACKSLASH).replace(/\\+/g, BACKSLASH);
}

// A path that starts in the folder and never climbs out of it.
function isInsideItsFolder(path) {
    var said = withBackslashes(path);

    return said.length > 0 && said.charAt(0) !== BACKSLASH && said.indexOf(":") < 0
        && !/(^|\\)\.\.(\\|$)/.test(said);
}

// What Play asks about, from every such file in the folder: nothing when
// there is only one thing to start, which is nearly every game.
//
// An add-on's file lies beside its game's and names the add-on's own number
// and its game's. What it names is left out: an add-on is not another game.
// exists says whether a program is really there, as a part of a game
// somebody did not install is still named.
function theProgramsPlayAsksAbout(files, exists) {
    var found = [], at, which, said, programs, known = {}, key;

    for (at = 0; at < files.length; at++) {
        said = files[at];

        if (!said || (said.rootGameId && said.gameId && String(said.rootGameId) !== String(said.gameId))) {
            continue;
        }

        programs = theProgramsItNames(said);

        for (which = 0; which < programs.length; which++) {
            key = (programs[which].run + "|" + programs[which].args).toLowerCase();

            if (!known["is " + key] && exists(programs[which].run)) {
                known["is " + key] = true;

                // The one GOG itself starts comes first.
                if (programs[which].first) {
                    found.unshift(programs[which]);
                } else {
                    found.push(programs[which]);
                }
            }
        }
    }

    return found.length > 1 ? toldApart(found.slice(0, MOST_PROGRAMS_ASKED_ABOUT)) : [];
}

// Two programs of one name are two buttons that say the same: each says
// its file as well.
function toldApart(programs) {
    var at, other, twice, names = [];

    for (at = 0; at < programs.length; at++) {
        twice = false;

        for (other = 0; other < programs.length; other++) {
            twice = twice || (other !== at && programs[other].name.toLowerCase() === programs[at].name.toLowerCase());
        }

        names.push(programs[at].name
            + (twice ? " (" + programs[at].run.substring(programs[at].run.lastIndexOf(BACKSLASH) + 1) + ")" : ""));
    }

    for (at = 0; at < programs.length; at++) {
        programs[at].name = names[at];
    }

    return programs;
}

// How many of the programs from one on are shown together: as many as leave
// Cancel on the page, and never fewer than one. fits answers whether the page
// holds that many with More under them, when there are others. Seven were one
// too many for Cancel on every look, 28 December 2026.
function howManyProgramsAreShown(count, from, fits) {
    var many;

    for (many = count - from; many > 1; many--) {
        if (fits(many)) {
            return many;
        }
    }

    return 1;
}

// Where the next page of them begins, back at the first after the last.
function theNextProgramsFrom(count, from, many) {
    return from + many < count ? from + many : 0;
}

// The files of that kind in a game's folder, read. One that cannot be read
// is as good as none: Play then starts what it always started.
function whatGogSaysCanBeStarted(folder) {
    var files, each, out = [];

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        for (each = new Enumerator(files.GetFolder(String(folder)).Files); !each.atEnd(); each.moveNext()) {
            if (/^goggame-\d+\.info$/i.test(each.item().Name)) {
                try {
                    out.push(whatAFileSays(readUtf8(each.item().Path)));
                } catch (cannotReadIt) {
                }
            }
        }
    } catch (noSuchFolder) {
    }

    return out;
}

// The programs of the copy on this machine that Play asks about, or none.
// A folder of files the menu copied has the program its disc says, which
// somebody picked, and nothing is asked about it.
function theProgramsOfTheCopy(where) {
    if (!where || !where.exe || where.ofFiles) {
        return [];
    }

    return theProgramsPlayAsksAbout(whatGogSaysCanBeStarted(where.dir), function (run) {
        return !thereIsNo(theGamesFolder(where.dir, run), false);
    });
}

// The folder a program is started in: the one GOG says, or its own.
function whereAProgramStarts(folder, program) {
    var cut = program.run.lastIndexOf(BACKSLASH);

    return theGamesFolder(folder, program.from || (cut < 0 ? "" : program.run.substring(0, cut)));
}

// What the page that asks says over the buttons.
function whichProgramSays(name, programs) {
    return name + " has " + programs.length + " programs. Which one?";
}

// A name on two lines of a button that is so high inside its border: how
// high a line is, how large its letters are and what is left clear above, or
// nothing on a button too low for two lines anybody can read.
//
// Cut with three dots, "STRONGHOLD CRUSADE..." and "STRONGHOLD CRUSADER HD"
// were the two buttons of the first real game tried on the test machine, 28
// December 2026: the names of two programs of one game begin the same, so
// the cut falls exactly where they start to differ.
function theTwoLinesOfAButton(high) {
    var line = Math.min(16, Math.floor(high / 2));

    return line < 12 ? null : { line: line, size: Math.min(11, line - 3), above: Math.floor((high - 2 * line) / 2) };
}
