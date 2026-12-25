// How a button's words are made to fit it, loosest first: as the page is
// drawn, then with the letters closer, then touching, then a size smaller.
//
// A button holds about twenty-one letters at the spacing the menu is drawn
// with, measured in the real menu on 2026-11-22: 192 pixels. "Remove the
// copy, 650 MB" is 203, and was cut to "REMOVE THE COPY, 650..." with the one
// figure that mattered gone. "Copy and play disc 1 of 2" had been cut the
// same way since sets began. The words are right, so the letters give.
var HOW_WORDS_ARE_SQUEEZED = [
    { spacing: "", size: "" },
    { spacing: "0.6px", size: "" },
    { spacing: "0", size: "" },
    { spacing: "0", size: "10px" }
];

// One of those as it is written at the size somebody chose for the menu:
// the tightest is a pixel under the buttons' own, whatever that is, and the
// others leave the size as the page set it. Since 2.0.6, xniwo,
// discwright#98, 23 November 2026, where the buttons' size became a choice.
// Without one it is 10, a pixel under the 11 the menu always had.
function atTheSizeChosen(how, look) {
    if (!how || how.size === "") {
        return how;
    }

    var own = look ? Number(look.buttonSize) : NaN;

    return { spacing: how.spacing, size: (own >= 8 && own <= 20 ? own - 1 : 10) + "px" };
}

// The first of those that fits, asked of whoever can measure, or the
// tightest when none does. fits is handed one of them and says yes or no.
function theSqueezeThatFits(fits) {
    var i;

    for (i = 0; i < HOW_WORDS_ARE_SQUEEZED.length; i++) {
        if (fits(HOW_WORDS_ARE_SQUEEZED[i])) {
            return HOW_WORDS_ARE_SQUEEZED[i];
        }
    }

    return HOW_WORDS_ARE_SQUEEZED[HOW_WORDS_ARE_SQUEEZED.length - 1];
}

// The squeeze a name gets, a game's or an add-on's: the first that makes it
// fit, or none at all. A name that does not fit even drawn closest runs
// along its button under the pointer and the keys, at its own size, rather
// than being made smaller and run as well. xniwo, discwright#98,
// 20 December 2026: "Smaller or compact text still shows even though you
// now have scrolling text for longer game names". Words that are not a name
// cannot run, and still get the tightest: see theSqueezeThatFits.
function theSqueezeForAName(fits) {
    var i;

    for (i = 0; i < HOW_WORDS_ARE_SQUEEZED.length; i++) {
        if (fits(HOW_WORDS_ARE_SQUEEZED[i])) {
            return HOW_WORDS_ARE_SQUEEZED[i];
        }
    }

    return HOW_WORDS_ARE_SQUEEZED[0];
}

// What an add-on's button says on its own game's screen: its name, without
// the game's name in front of it.
//
// GOG names a DLC after its game, "Harbour Tales - The North Isles", so seven
// DLC under the game's own name were seven buttons reading "Harbour Tales -
// Th..." and nothing to tell them apart, which is where the cut fell. Found
// recording the scrolling add-ons for the Reddit reader with seven, 2026-11-14.
//
// Only where the game's name is followed by a dash or a colon, the way GOG
// writes it, so a name that merely begins the same ("Grim Fandango Remastered
// Soundtrack") keeps every word. The hover keeps the whole name either way.
function withoutTheGamesName(name, game) {
    var text = String(name || "");
    var own = String(game || "");
    var rest;

    if (own === "" || text.substring(0, own.length).toLowerCase() !== own.toLowerCase()) {
        return text;
    }

    rest = text.substring(own.length);

    if (!/^\s*[-:\u2013\u2014]/.test(rest)) {
        return text;
    }

    rest = rest.replace(/^\s*[-:\u2013\u2014]+\s*/, "");

    return rest === "" ? text : rest;
}

// An add-on's name without the version, the architecture and the build GOG
// writes after it.
//
// A real disc, Metro Exodus on 2026-11-20: the DLC buttons read "SAMS STORY
// 3.0.8.39..." and "THE TWO COLONELS 3.0...", because a DLC is named from
// its file and GOG's file names end "_3.0.8.39_(64bit)_(62413)". None of
// that tells one DLC from another, and it used up the room the name needed.
//
// Only a version with a dot in it, so "Fallout 2" and "Soundtrack 2" keep
// their number, and never down to nothing.
function withoutItsVersion(name) {
    var text = String(name || "");

    // Where an update goes to is all its button says.
    if (/^Update to /.test(text)) {
        return text;
    }

    var cut = text.replace(/(\s*\([^()]*\))+\s*$/, "");

    cut = cut.replace(/\s+gog\s+[0-9][0-9a-z.]*\s*$/i, "");
    cut = cut.replace(/(\s*\([^()]*\))+\s*$/, "");
    cut = cut.replace(/\s+v?[0-9]+(\.[0-9a-z]+)+\s*$/i, "");
    cut = cut.replace(/\s+$/, "");

    return cut === "" ? text : cut;
}

// What the buttons of a game's add-ons say, one for each, in their order:
// each name without the game's in front and without its version after.
//
// Two that come out the same keep their versions, because two buttons that
// read alike are worse than two long ones: somebody who put both builds of
// one DLC on a disc has to be able to tell them apart.
function whatTheAddOnButtonsSay(names, game) {
    var short = [], said = [], seen = {}, i, key;

    for (i = 0; i < names.length; i++) {
        short.push(withoutItsVersion(withoutTheGamesName(names[i], game)));
        key = short[i].toLowerCase();
        seen[key] = (seen[key] || 0) + 1;
    }

    for (i = 0; i < names.length; i++) {
        said.push(seen[short[i].toLowerCase()] > 1 ? withoutTheGamesName(names[i], game) : short[i]);
    }

    return said;
}

// Whether a press on an add-on's button starts it: the game is installed,
// and no add-on's installer is already running.
//
// On the real disc a DLC's installer took a while to show itself, the
// button looked as it had before it was pressed, and it was pressed again:
// two installers for one DLC. The menu watched the game's installer and
// said so on its button, and did neither for an add-on.
function anAddOnMayStart(gameIsInstalled, oneIsRunning) {
    return canRunAddOnYet(gameIsInstalled) && !oneIsRunning;
}

// The line under the buttons once an add-on's installer has closed. The
// menu cannot tell whether it finished or was cancelled, so it says only
// what it knows.
function whatAnAddOnLeft(name) {
    return "The installer for " + name + " has closed.";
}

// The file an installer runs as, which is how Windows lists it while it runs.
function theFileOf(path) {
    return String(path || "").split("/").join(BACKSLASH).split(BACKSLASH).pop();
}

// Whether this game is on the machine the disc is in.
//
// Asked about the name it was REGISTERED under, which is not always the name on
// the disc: the folder may have been renamed, and the disc remembers both.
function isInstalled(game) {
    if (!game) {
        return false;
    }

    return whereTheGameIs(game.match || game.name) !== null;
}

// What the one coloured button says of this game on this machine: Install,
// Play, or Open when what is on the machine has nothing to start it, which
// is a folder of files nobody picked a program out of.
function whatTheBigButtonSays(game) {
    var where = game ? whereTheGameIs(game.match || game.name) : null;

    return whatToDoWith(game, where === null ? false : (where.exe ? true : "opens"));
}

