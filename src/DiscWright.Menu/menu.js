// The disc menu's own logic.
//
// This file is carried onto every disc as AUTORUN\menu.js and included by
// menu.hta. It is IDENTICAL on every disc: nothing is substituted into it, no
// placeholder reaches it, and the parts that differ from disc to disc live in a
// data block in the HTA instead.
//
// That split is the whole point. In v1 this logic was embedded in the HTA
// alongside the generated data, where nothing could reach it: the menu is
// invisible to UI Automation, so neither xUnit nor the window suite can drive
// it, and it has never had a test in either version. As a file of its own it
// can be run under cscript.exe against written inputs, which is what
// TheMenuScript does.
//
// WHAT MAY NOT BE IN HERE. It has to parse and run under both mshta and
// cscript, so nothing at the top level may touch window, document, or WScript.
// Functions only, and arithmetic over values handed in. Anything that needs a
// window belongs in the HTA.
//
// JScript, not modern JavaScript. The oldest machine this has to run on is
// Windows XP: no let, no const, no arrow functions, no JSON, no Array.forEach,
// no trailing commas.

// What the menu's window is called. A disc on its own is just the game; a disc
// in a set says which one it is, because somebody holding three discs needs to
// know what is in their hand without putting it in a drive.
// The separator a registry path is made of, built from its code so that
// nothing that copies this file can halve it.
var BACKSLASH = String.fromCharCode(92);

function discTitle(gameName, discNumber, discsInSet) {
    if (discsInSet <= 1) {
        return gameName;
    }
    return gameName + " (disc " + discNumber + " of " + discsInSet + ")";
}

// How fast this drive is actually reading, in bytes per second.
//
// Only files that took more than a second count. A thousand tiny files copied
// in no measurable time would otherwise divide by nearly nothing and claim a
// rate of gigabytes a second, and the bar would jump to 99 and sit there.
//
// And only files of 16 MB or more. The first files on a disc are the small
// ones, autorun.inf, the icon, the set's own list, and they are read while
// the drive is still spinning up: 60 KB in a second and a half is a rate of
// 40 KB a second, which says nothing about the drive and everything about
// the moment. At that rate a 4 GB file barely moves the bar, and on the
// owner's Dead Space set both big files sat at 0% until they were done.
function rateFrom(samples, seedRate) {
    var bytes = 0;
    var seconds = 0;

    for (var i = 0; i < samples.length; i++) {
        if (samples[i].seconds > 1 && samples[i].bytes >= ENOUGH_TO_TIME) {
            bytes += samples[i].bytes;
            seconds += samples[i].seconds;
        }
    }

    if (seconds <= 0) {
        return seedRate;
    }

    return Math.floor(bytes / seconds);
}

// The rate to start with, before anything has been copied: 8x CD.
//
// A guess, and it says so. It is only used until the first file big enough to
// time has finished, after which rateFrom takes over with something measured.
function startingRate() {
    return 1228800;
}

// The smallest file whose time says anything about the drive: see rateFrom.
var ENOUGH_TO_TIME = 16777216;

// The guess to start with for a disc holding this many bytes. More than a
// CD can hold is a DVD, and a DVD drive reads several times faster than the
// 8x CD guess, which crawled across a DVD's big files: 4x DVD, 5.5 MB a
// second, which nearly every drive beats, so the bar is more likely to jump
// forward at the end of a file than to run ahead and wait.
function startingRateFor(bytesOnTheDisc) {
    return bytesOnTheDisc > 943718400 ? 5540000 : startingRate();
}

// How far along the copy is, as a whole number.
//
// Exact for the files that have finished, and estimated for the one in flight,
// because nothing on a disc can see inside a copy that is happening: robocopy
// writes its percentages at the end and locks its log, the destination is
// pre-sized to its full length the moment the copy starts, and no script host
// on a disc can read part of a binary file. There is no performance counter for
// an optical drive either.
//
// Never 100. The last thing to happen is the check, and a bar that says 100
// while the machine is still working reads as a program that has stopped
// responding.
function percentDone(bytesFinished, secondsOnTheCurrentFile, rate, bytesInAll) {
    if (bytesInAll <= 0) {
        return 0;
    }

    var guessed = bytesFinished + Math.floor(secondsOnTheCurrentFile * rate);

    if (guessed > bytesInAll) {
        guessed = bytesInAll;
    }

    var percent = Math.floor((guessed * 100) / bytesInAll);

    if (percent > 99) {
        percent = 99;
    }

    if (percent < 0) {
        percent = 0;
    }

    return percent;
}

// How tall the list of games may be on the screen that picks one, in pixels.
//
// The panel is 480 high and never scrolls, and each game takes 47 of it, so
// a disc of more than seven games used to lose the rest off the bottom with
// no way to reach them. xniwo found it on 2.0.1, discwright#98, together
// with the screen having no Exit at all. The list now gets whatever is left
// above the Exit button, and scrolls when the games need more than that.
// Never less than one game's worth, so a heading that wraps over three lines
// still leaves something to pick.
function chooserListRoom(panelHeight, bottomPadding, listTop, belowTheList) {
    var room = panelHeight - bottomPadding - listTop - belowTheList;

    return room < 47 ? 47 : room;
}

// The room a list has when a design gave it a box of its own: the box's
// height, less what stands over the list inside it, which is "Pick a game"
// on the main menu and Install or Play on a game's screen. Never less than
// one button and the gap under it, as chooserListRoom never is: a box too
// short for what stands over the list still shows one thing to press.
//
// The owner, 7 December 2026: "can pick a game menu be resized?" Until then
// the only room a list had was what the panel left it.
function theRoomOfAListApart(high, above) {
    var room = high - above;

    return room < 47 ? 47 : room;
}

// The room a line of words under a list takes from it: its own height and
// the gap under the last button, less the four pixels the line is drawn up
// into that gap. None when it says nothing, and so has no height.
function theRoomALineUnderAListTakes(high, gap) {
    return high > 0 ? high + gap - 4 : 0;
}

// How tall a list cut short is: as many whole buttons as the room holds, and
// one at least, without the gap under the last of them. button is the height
// of one, gap the space under each.
//
// The room left is any number of pixels, and a list of that height ended in
// the middle of a button: on a design with a short panel, a manual and
// extras, the second game showed the top half of its name straight above
// Manual, which reads as a fault (the owner, 7 December 2026). The list's
// scrollbar says there is more.
function aListOfWholeButtons(room, button, gap) {
    var whole = Math.floor((room + gap) / (button + gap));

    return (whole < 1 ? 1 : whole) * (button + gap) - gap;
}

// How many pixels of the empty space under the panel's last button a list
// cut short takes, of the most it may: what one more whole button is short
// by, or nothing when that space cannot buy one.
//
// The same design showed one game of three, sixteen pixels short of a
// second, above twenty-eight pixels of nothing. A list of one button hides
// that there is a list at all.
function whatTheFootLends(room, button, gap, most) {
    var has = Math.floor((room + gap) / (button + gap));
    var could = Math.floor((room + most + gap) / (button + gap));

    if (most <= 0 || could <= has || could < 1) {
        return 0;
    }

    return could * (button + gap) - gap - room;
}

// What the foot of the panel still has to lend a list: the most it may, less
// whatever the list already took of it by being given one game's worth where
// there was room for less. room is what the list was given, real what there
// was. Lent twice, the last button under the list left the panel.
function theFootHasToLend(room, real, most) {
    var left = most - (room > real ? room - real : 0);

    return left < 0 ? 0 : left;
}

// Whether a list cut to whole buttons still holds a button it does not show.
// holds is what the browser says the list's buttons take, which counts the
// gap under the last of them; shows is the height the list was given.
//
// Seen on 7 December 2026 in the scroll design with three games: the room
// was eight short of the three, the foot of the panel lent the eight, and
// all three showed whole, yet the list had a scrollbar, because the gap
// under the third was still there to be scrolled to. A bar that moves eight
// pixels and uncovers nothing says there is more when there is not.
function aListHasMoreToShow(holds, shows, gap) {
    return holds - gap > shows;
}

// Where a turn of the wheel leaves a list: one whole button further on for
// each notch, notches being positive towards the end. at is how far the list
// is scrolled, step how far one button is from the next, gap included, and
// most how far it can be scrolled. The last stop is the end, which is a gap
// past a whole button, so it is gone to from the button before it rather
// than reached by a step of a few pixels that uncovers nothing.
//
// The wheel moved a list by what Windows gives a notch, about two thirds of a
// button, and left two halves of buttons where one whole stood: measured on
// 11 December 2026 on The Witcher's menu with nine games, 12 and then 24
// pixels a notch over a list that shows one button of 40.
function whereTheWheelLeavesAList(at, step, most, notches) {
    var row, to, i;

    if (step <= 0 || most <= 0) {
        return 0;
    }

    to = at;

    for (i = 0; i < Math.abs(notches); i++) {
        row = Math.round(to / step);
        to = (notches > 0 ? row + 1 : row - 1) * step;

        if (notches > 0 && to > most - step / 2) {
            to = most;
        }

        if (to < 0) {
            to = 0;
        }

        if (to > most) {
            to = most;
        }
    }

    return to;
}

// Which arrow of a list's scrollbar a press at x, y is on: 1 for the one at
// its foot, -1 for the one at its head, 0 for anywhere else, the thumb and
// the track included. box is the list's on the page and barWide how wide
// its bar is, which is also how tall each arrow is.
//
// Asked because nothing else says. On the test machine on 13 December 2026
// the list's componentFromPoint answered "outside" for every point of its
// bar, so a press there is placed by where it is. A list with no bar has
// no arrows.
function whichArrowIsPressed(x, y, box, barWide) {
    if (!box || barWide <= 0 || x < box.right - barWide || x >= box.right || y < box.top || y >= box.bottom) {
        return 0;
    }

    return y < box.top + barWide ? -1 : y >= box.bottom - barWide ? 1 : 0;
}

// How long after a step of an arrow the next is still taken as the same
// press held. Windows repeats a held arrow sooner than this, and the list
// never hears the press let go: on the test machine no mouseup came from a
// press on its bar. So a press is over once its steps stop coming.
var AN_ARROW_IS_HELD_FOR = 800;

// How wide a list's scrollbar is in an HTA, when it cannot be measured.
var A_LISTS_BAR_IS = 17;

// The room a panel keeps either side of its buttons.
var BESIDE_THE_BUTTONS = 22;

// Where a list's scrollbar stands when the list is cut short: beside its
// buttons, in the room the panel keeps to their right, and not inside the
// list. reach is how far the list is let out to the right to hold it, and
// gap what is left between the buttons and the bar.
//
// Inside the list the bar took its 17 pixels off every button in it, so on a
// disc of nine games the games were 17 narrower than Manual, Extras and Exit
// straight under them, and the right edges of one column did not line up.
// The owner, 7 December 2026: "maybe users will want all button to be the
// same size and scroolbar near it".
//
// bar is what the bar takes, measured on the page, because the gap is what
// is left of the room once it has stood there: a bar taken for 17 that is
// really 18, as one can be on a screen that enlarges everything, would
// leave the games a pixel narrower than Exit again. Not measured, it is 17.
//
// A list that shows all it holds has no bar and reaches nowhere. And with
// less room beside the buttons than a bar is wide, which no panel has today,
// the bar stays where it always was rather than run off the panel.
function whereAListsBarStands(scrolls, beside, bar) {
    var wide = bar > 0 ? bar : A_LISTS_BAR_IS;

    if (!scrolls || !(beside >= wide)) {
        return { reach: 0, gap: 0 };
    }

    return { reach: beside, gap: beside - wide };
}

// The height of the box the line under the screen scrolls in, for the room
// left: as much of it as holds whole lines, and two lines at least. above is
// the space before the first line, line the height of one.
//
// The room left is any number of pixels, and a box of that height cut its
// last line through the middle: found measuring every look of the menu in
// the real mshta on 24 November 2026, a long heading at Largest in Courier
// New leaving the disc check's sentence half a line short.
function aBoxOfWholeLines(room, above, line) {
    var lines = Math.floor((room - above) / line);

    return above + (lines < 2 ? 2 : lines) * line;
}

// Which screen the menu opens on.
//
// One game and it opens on that game, because a chooser offering one choice is
// a door with one door behind it. Several and it opens on the chooser, because
// picking is the first thing somebody has to do.
function whichScreenToOpenOn(games) {
    if (!games || games.length <= 1) {
        return "game";
    }
    return "chooser";
}

// One game out of the list, or nothing.
//
// Bounds checked, because the index comes from whatever the menu was told, and
// an index past the end in JScript is not an error: it is undefined, and the
// next line asks undefined for its name and the whole menu stops.
function gameAt(games, index) {
    if (!games || index < 0 || index >= games.length) {
        return null;
    }
    return games[index];
}

// What the one coloured button on a game's screen says.
//
// A game with an installer is installed. A game with nothing to install is
// copied and played from wherever it was copied to, because a game run off a
// disc cannot save: the disc is read only, and the first time it tries to write
// a save it either fails or silently writes nowhere.
function whatToDoWith(game, installed) {
    if (!game) {
        return "";
    }

    // Already on the machine, so the thing somebody came to do is play it.
    // Offering to install it again over the top is how a save game dies.
    if (installed === true) {
        return "Play";
    }

    if (game.runs && game.runs.length > 0) {
        return "Install";
    }

    // NOTHING WAS PICKED TO START IT, so nothing is going to be started.
    // The menu copies the folder and opens it, and the window that built
    // the disc says exactly that when the question of which file starts the
    // game is cancelled. The button said "Copy and play" regardless, so the
    // disc promised a game it was never going to run and the two halves of
    // the program disagreed about the same disc. Seen on a real disc,
    // 2026-11-05, case 7 part 3.
    if (!game.plays || String(game.plays).length === 0) {
        return "Copy and open";
    }

    return "Copy and play";
}

// Whether an add-on can be pressed yet.
//
// THE GAP THIS FIXES. On the menu as it was, an add-on was just another button:
// press the soundtrack installer before the game and it runs, and a patch run
// before its base is worse than that, because it half-applies to nothing and
// leaves no sign that it did.
//
// So an add-on is dead until its game is on the machine, and says so in the one
// line it has.
function canRunAddOnYet(gameIsInstalled) {
    return gameIsInstalled === true;
}

// What an add-on's line says underneath it.
//
// Empty when it can be pressed, because a button that works needs no
// explanation and a line of text under every button is a menu nobody reads.
//
// It says why, since 2026-11-14: "Install the game first, then this." under
// seven DLC asked which "this", and did not say why the buttons were grey. The
// count is of buttons, so a chain of patches folded into one Update is one.
// "game first" is held together, because the line wraps in the panel and
// "first." alone on a line of its own looked like something had fallen off.
function whatAnAddOnSays(gameIsInstalled, buttons) {
    if (canRunAddOnYet(gameIsInstalled)) {
        return "";
    }
    return buttons > 1
        ? "These add to the game, so install the game\u00a0first."
        : "This adds to the game, so install the game\u00a0first.";
}

// The number GOG gives a build, which an update's name ends in: 88294 in
// "Update 1.5.12459 (88294)". Nothing when the name ends in none.
function theBuildOfAnUpdate(name) {
    var found = /\((\d+)\)\s*$/.exec(String(name === null || name === undefined ? "" : name));

    return found ? parseInt(found[1], 10) : null;
}

// The version an update's name says, without "Update " and without the build.
function theVersionOfAnUpdate(name) {
    var said = String(name === null || name === undefined ? "" : name).replace(/^Update /, "");

    return said.replace(/\s*\(\d+\)\s*$/, "");
}

// Which of two versions is the earlier, a part at a time and a number as a
// number: below nought when the first is, above when the second is.
function whichVersionIsEarlier(one, two) {
    var a = String(one).split("."), b = String(two).split("."), i, x, y;

    for (i = 0; i < a.length || i < b.length; i++) {
        if (i >= a.length) { return -1; }
        if (i >= b.length) { return 1; }

        x = parseInt(a[i], 10);
        y = parseInt(b[i], 10);

        if (!isNaN(x) && !isNaN(y) && x !== y) {
            return x < y ? -1 : 1;
        }

        // The same number, or no number in one of them: as written, so that
        // 11833 comes before 11833a.
        if (a[i] !== b[i]) {
            return a[i] < b[i] ? -1 : 1;
        }
    }

    return 0;
}

// Which of two updates runs first.
//
// They were put in order as text until 16 December 2026, and as text
// "Update 1.10" comes before "Update 1.2": a disc rehearsed with twelve
// updates ran the tenth second and called itself "Update to 1.9". Hollow
// Knight's own four went wrong the same way, "1.5.78.11833a" last where it
// is the first. GOG's build number settles it wherever both names carry
// one, as the window trusts it first when it judges a patch against its
// installer, and otherwise the versions are compared as numbers.
function whichUpdateRunsFirst(one, two) {
    var a = theBuildOfAnUpdate(one), b = theBuildOfAnUpdate(two), byVersion;

    if (a !== null && b !== null && a !== b) {
        return a < b ? -1 : 1;
    }

    byVersion = whichVersionIsEarlier(theVersionOfAnUpdate(one), theVersionOfAnUpdate(two));

    if (byVersion !== 0) {
        return byVersion;
    }

    if (one === two) { return 0; }
    return one < two ? -1 : 1;
}

// How the add-ons of one game are ordered.
//
// Patches before everything else, and among patches the earliest version first,
// because a patch applies to the version before it and running 1.3 before 1.2
// is how somebody ends up with a game that will not start. Everything else
// keeps the order it was added in, which is the order somebody chose.
function addOnsInOrder(addOns) {
    var patches = [], others = [], i;

    for (i = 0; i < addOns.length; i++) {
        if (addOns[i].name.indexOf("Update ") === 0) {
            patches.push(addOns[i]);
        } else {
            others.push(addOns[i]);
        }
    }

    patches.sort(function (a, b) {
        return whichUpdateRunsFirst(a.name, b.name);
    });

    return patches.concat(others);
}

// ===========================================================================
// Is this game already on the machine?
//
// The one question the menu could not answer. Until now every add-on stayed
// dead for ever and the main button always said Install, even to somebody who
// had the game installed and only wanted to play it.
//
// GOG writes what it installs into the registry, and that is what this reads.
// ===========================================================================

// A name with everything but letters and digits taken out.
//
// GOG's registry name drops and changes punctuation: it writes "The Witcher
// Enhanced Edition Director's Cut" where the folder said "The Witcher -
// Enhanced Edition". Compared as written, those are two different games.
//
// The trademark marks come out first and on their own, because they are the
// one kind of punctuation that leaves a LETTER behind. GOG registers Empire at
// War as "STAR WARS(R): Empire At War(TM)", and dropping only the brackets
// leaves an r and a tm wedged into the middle of the name, which matches
// nothing.
function nameAsItCompares(name) {
    return String(name)
        .toLowerCase()
        .replace(/\((r|tm|c)\)/g, "")
        .replace(/[\u00ae\u2122\u00a9]/g, "")
        .replace(/[^a-z0-9]+/g, "");
}

// The words of a name, lower case, with the trademark marks and the
// apostrophes taken out first, so "Director's" is one word and "Wars(R)" is
// "wars".
//
// A "The" put at the end after a comma, as in a list sorted by name, goes back
// in front. GOG's installer for Arena calls it "Elder Scrolls - Arena, The" and
// registers it as "The Elder Scrolls: Arena", so the disc's Arena said Install
// with Arena installed: found on a real CD-R, 5 December 2026.
function wordsOfAName(name) {
    var parts = String(name)
        .toLowerCase()
        .replace(/^(.*\S)\s*,\s*the\s*$/, "the $1")
        .replace(/\((r|tm|c)\)/g, " ")
        .replace(/[\u00ae\u2122\u00a9]/g, " ")
        .replace(/['\u2019]/g, "")
        .split(/[^a-z0-9]+/);
    var words = [], at;

    // A loop rather than filter: the suite runs this under cscript, whose
    // JScript 5.8 has no filter on an array.
    for (at = 0; at < parts.length; at++) {
        if (parts[at].length > 0) {
            words.push(parts[at]);
        }
    }

    return words;
}

// Whether a word says "the next one in a series": 2, 3D, II, IV. An ordinal
// does not, because "Duke Nukem 3D: 20th Anniversary World Tour" is still
// Duke Nukem 3D.
function isASequelsWord(word) {
    if (/^[0-9]+(st|nd|rd|th)$/.test(word)) {
        return false;
    }

    return /^[0-9]/.test(word) || /^(ii|iii|iv|v|vi|vii|viii|ix|x|xi|xii|xiii)$/.test(word);
}

// Whether the words after a game's name only say which edition of it this is:
// nothing at all, "Gold", "Game of the Year", "The Final Cut", "20th
// Anniversary World Tour", or one name of its own and then "Edition" or "Cut",
// as in "Atomic Edition".
//
// Anything else is another game. A number was not enough to say so: with
// Duke Nukem: Manhattan Project or Duke Nukem Forever installed, a disc's
// Duke Nukem said Play and would have started that one instead. Found checking
// the fix for xniwo's Duke Nukem 2, discwright#98, 2 December 2026.
//
// EVERY WORD, not the first: judged by the first alone, Worms Ultimate Mayhem
// was an edition of Worms. And "Anniversary" needs its ordinal or "Edition",
// because Tomb Raider: Anniversary is not Tomb Raider.
//
// A REMAKE IS ANOTHER GAME. Enhanced, Definitive, Remastered, Redux, Classic
// and HD are sold beside the original with an installer of their own: a
// disc's Mafia must not start Mafia: Definitive Edition.
function onlyNamesAnEdition(after) {
    var at = 0;

    if (/(^| )(enhanced|definitive|remastered|remaster|redux|classic|hd)( |$)/.test(after.join(" "))) {
        return false;
    }

    while (at < after.length) {
        if (/^[0-9]+(st|nd|rd|th)$/.test(after[at]) && after[at + 1] === "anniversary") {
            return true;
        }

        if (after.slice(at, at + 4).join(" ") === "game of the year") {
            at += 4;
        } else if (/^(the|edition|complete|gold|goty|deluxe)$/.test(after[at])) {
            at += 1;
        } else if (/^(edition|cut)$/.test(after[at + 1] || "")) {
            at += 2;
        } else {
            return false;
        }
    }

    return true;
}

// Where the words of the shorter name sit, whole and in order, inside the
// longer one, or -1.
function whereTheWordsSit(shorter, longer) {
    var from, at;

    for (from = 0; from + shorter.length <= longer.length; from++) {
        for (at = 0; at < shorter.length && longer[from + at] === shorter[at]; at++) {
        }

        if (at === shorter.length) {
            return from;
        }
    }

    return -1;
}

// How sure the menu is that the name in the registry and the name on the disc
// are the same game: 2 for the same name, 1 for one inside the other, 0 for
// two different games.
//
// Either may be the longer: GOG sometimes registers more words than the folder
// had, and sometimes fewer. So one may sit inside the other, as whole words,
// with two guards:
//
//   A registry name shorter than six letters is not allowed to swallow ours,
//   because "AI" inside anything is not a match.
//
//   NEVER ACROSS A SEQUEL. The words after the shorter name must not start
//   with a number or a roman numeral. Letters alone let "Duke Nukem" sit
//   inside an installed "Duke Nukem 2", so a disc's Duke Nukem said Play and
//   would have started its sequel: xniwo, discwright#98, 30 November 2026.
//   "Gothic" inside "Gothic 3" was allowed on purpose until then, and that
//   was the same mistake. A match missed offers Install, which is safe; a
//   wrong one starts the wrong game.
//
//   NOR ACROSS A SUBTITLE. What follows the shorter name may only say which
//   edition it is, so "Duke Nukem" is not "Duke Nukem: Manhattan Project".
//
//   NOR WITH WORDS IN FRONT, except "The": "Monkey Island" is not "Return to
//   Monkey Island". Both names are GOG's own, the disc's read off the
//   installer, so a name that has to be guessed at this far is rare.
function howSureTheSameGame(registryName, ourName) {
    var theirs = wordsOfAName(registryName);
    var ours = wordsOfAName(ourName);
    var shorter, longer, at;

    if (theirs.length === 0 || ours.length === 0) {
        return 0;
    }

    if (theirs.join("") === ours.join("")) {
        return 2;
    }

    if (theirs.length === ours.length) {
        return 0;
    }

    shorter = theirs.length < ours.length ? theirs : ours;
    longer = shorter === theirs ? ours : theirs;

    if (shorter === theirs && theirs.join("").length < 6) {
        return 0;
    }

    at = whereTheWordsSit(shorter, longer);

    if (at < 0) {
        return 0;
    }

    // Nor with words in front: see above.
    if (at > 1 || (at === 1 && longer[0] !== "the")) {
        return 0;
    }

    if (at + shorter.length < longer.length && isASequelsWord(longer[at + shorter.length])) {
        return 0;
    }

    // And never across a subtitle: see onlyNamesAnEdition.
    if (!onlyNamesAnEdition(longer.slice(at + shorter.length))) {
        return 0;
    }

    return 1;
}

// Whether the name in the registry and the name on the disc are the same game.
function isTheSameGame(registryName, ourName) {
    return howSureTheSameGame(registryName, ourName) > 0;
}

// The installed copy to play, chosen from what GOG registered, or null.
//
// Each entry is one game's registry values: { name, path, exe, exeFile,
// launchParam, workingDir }. Kept apart from the reading of the registry, so
// that cscript can check the choosing without a registry to read.
//
// The same name beats one inside another: with Duke Nukem and Duke Nukem 3D
// Atomic Edition both installed, a disc's "Duke Nukem" is the first. And an
// entry is believed only when its program is really there, because an entry
// left behind by an uninstall that did not finish is the common case.
//
// GOG's own arguments and working folder go with it. For a DOS game the
// program is DOSBox, which needs -conf "..\dosbox_game.conf" and the DOSBOX
// folder to start in: run bare, from the game's folder, it stopped at Z:\>
// and did nothing, xniwo's Duke Nukem 2, discwright#98, 30 November 2026.
function theInstalledCopyOf(entries, match, exists, folderOf, joined) {
    var best = null, bestSure = 0, at, entry, sure, exe;

    for (at = 0; at < entries.length; at++) {
        entry = entries[at];
        sure = entry && entry.name ? howSureTheSameGame(entry.name, match) : 0;

        if (sure <= bestSure) {
            continue;
        }

        exe = entry.exe && exists(entry.exe) ? entry.exe
            : entry.path && entry.exeFile && exists(joined(entry.path, entry.exeFile)) ? joined(entry.path, entry.exeFile)
            : null;

        if (!exe) {
            continue;
        }

        best = {
            exe: exe,
            dir: entry.path || folderOf(exe),
            from: entry.workingDir || entry.path || folderOf(exe),
            args: entry.launchParam ? String(entry.launchParam).replace(/^\s+|\s+$/g, "") : ""
        };
        bestSure = sure;
    }

    return best;
}

// A way into WMI that exists in the engine this menu actually runs in.
//
// NOT GetObject, AND THE REASON IS THE DOCUMENT MODE. menu.hta asks for
// IE=9, because mode 9 is the only one with rgba that still applies the
// disc's icon. GetObject is a JScript 5 host global and the mode 9 engine
// does not expose it: every call throws ReferenceError, 'GetObject' is
// undefined. ActiveXObject survives, which is what hid this, because the
// FileSystemObject a line below kept working.
//
// What that cost: whereTheGameIs threw on its first line every time and
// returned null, so no game was ever seen as installed, so the big button
// always said Install and every add-on stayed dead for ever. Found on a
// real disc on 2026-11-04, with Hollow Knight installed and registered
// and the menu still refusing to believe it.
function wmiFor(area) {
    return new ActiveXObject("WbemScripting.SWbemLocator")
        .ConnectServer(".", "root" + BACKSLASH + area);
}

// Where an installed copy of this game is, or null.
//
// Read through WMI rather than with WScript.Shell, because the games are under
// a key named by a number nobody knows in advance, and only WMI can list the
// keys under a key. Both views are looked in: a 32 bit game on a 64 bit Windows
// registers under WOW6432Node and a 64 bit one does not.
//
// The folder matters as much as the executable. It is where GOG's own
// goggame-<id>.info sits, and that file is the only place a bundle admits to
// holding more than one game.
function whereTheGameIs(match) {
    var UNDER_LOCAL_MACHINE = 0x80000002;
    var bases = ["SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "Games",
                 "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "Games"];
    var files, registry, at, ids, which, key, name, entries = [];

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        registry = wmiFor("default").Get("StdRegProv");
    } catch (noRegistry) {
        // No WMI, or no permission to ask it. Not knowing is not the same as
        // knowing it is absent, but the menu has only one honest move either
        // way: leave the add-ons alone.
        return null;
    }

    for (at = 0; at < bases.length; at++) {
        ids = keysUnder(registry, UNDER_LOCAL_MACHINE, bases[at]);

        for (which = 0; which < ids.length; which++) {
            key = bases[at] + BACKSLASH + ids[which];
            name = oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "gameName");

            // Only the ones that might be this game are read any further.
            if (!name || !isTheSameGame(name, match)) {
                continue;
            }

            // The value names in any case: GOG writes "launchParam" for one
            // game and "LAUNCHPARAM" for another, and the registry does not
            // care which.
            entries.push({
                name: name,
                path: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "path"),
                exe: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "exe"),
                exeFile: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "exeFile"),
                launchParam: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "launchParam"),
                workingDir: oneStringFrom(registry, UNDER_LOCAL_MACHINE, key, "workingDir")
            });
        }
    }

    return theInstalledCopyOf(
        entries,
        match,
        function (path) { return files.FileExists(path); },
        function (path) { return files.GetParentFolderName(path); },
        function (folder, file) { return files.BuildPath(folder, file); });
}

// The names of the keys under one key, or an empty list.
function keysUnder(registry, where, key) {
    var asking, answer;

    try {
        asking = registry.Methods_.Item("EnumKey").InParameters.SpawnInstance_();
        asking.hDefKey = where;
        asking.sSubKeyName = key;
        answer = registry.ExecMethod_("EnumKey", asking);

        if (answer.ReturnValue !== 0 || answer.sNames === null) {
            return [];
        }

        return new VBArray(answer.sNames).toArray();
    } catch (nothingThere) {
        return [];
    }
}

// One string value, or null.
function oneStringFrom(registry, where, key, value) {
    var asking, answer;

    try {
        asking = registry.Methods_.Item("GetStringValue").InParameters.SpawnInstance_();
        asking.hDefKey = where;
        asking.sSubKeyName = key;
        asking.sValueName = value;
        answer = registry.ExecMethod_("GetStringValue", asking);

        if (answer.ReturnValue === 0) {
            return answer.sValue;
        }
    } catch (nothingThere) {
    }

    return null;
}

// Where the disc is, worked out from the menu's own address.
//
// AutoRun can start a disc file with no drive letter, so a relative path is no
// use and this has to come from the URL. The menu lives in AUTORUN, so the
// disc itself is one folder above it.
//
// A file URL arrives with leading slashes that are not part of the path,
// except on a network share, where two of them are. Learned in v1's launcher
// and worth having in one place: the launcher at the top of the disc solves
// the same problem for itself.
function theDiscIsAbove(menuUrl) {
    var cleaned = String(menuUrl || "").replace(/^file:/i, "").split("/").join(BACKSLASH);
    var leading = 0;
    var rest, cut;

    try {
        cleaned = decodeURIComponent(cleaned);
    } catch (notEncoded) {
    }

    while (cleaned.charAt(leading) === BACKSLASH) {
        leading++;
    }

    if (leading) {
        rest = cleaned.substring(leading);

        if (/^[A-Za-z]:/.test(rest)) {
            cleaned = rest;
        } else if (leading >= 3) {
            cleaned = BACKSLASH + BACKSLASH + rest;
        }
    }

    // Up twice: out of the file, then out of AUTORUN.
    for (cut = 0; cut < 2; cut++) {
        var at = cleaned.lastIndexOf(BACKSLASH);

        if (at <= 0) {
            return cleaned;
        }

        cleaned = cleaned.substring(0, at);
    }

    // A disc at the top of its drive is "D:\", never "D:". To Windows, "D:"
    // means whichever folder is current on D, so a set copied robocopy "D:"
    // from D:\AUTORUN when somebody had opened the disc in Explorer and
    // double-clicked menu.hta there, and said its files "would not copy" and
    // the disc "may be scratched". The check and Copy and play read the same
    // root. AutoPlay starts the menu from the top of the disc, which is why
    // every disc burned so far installed. Found on the VM on 2026-11-12.
    if (/^[A-Za-z]:$/.test(cleaned)) {
        cleaned += BACKSLASH;
    }

    return cleaned;
}

// A path on the disc, out of the one the builder wrote into the facts.
//
// Those are written with forward slashes, because they go into a script rather
// than into a Windows API, and they are relative to the root of the disc
// because a disc does not know which letter it will be given.
function onTheDisc(discFolder, relative) {
    var parts, at, path;

    if (!relative) {
        return "";
    }

    parts = String(relative).split("/");
    path = String(discFolder || "");

    for (at = 0; at < parts.length; at++) {
        if (parts[at] === "") {
            continue;
        }

        if (path.length > 0 && path.charAt(path.length - 1) !== BACKSLASH) {
            path += BACKSLASH;
        }

        path += parts[at];
    }

    return path;
}

// What pressing the one big button should actually do.
//
// A game's own folder on the disc.
//
// THE EMPTY ONE IS THE ORDINARY ONE. A game that is the only thing on a disc
// sits at the root, beside the menu and the autorun, and its folder is the
// empty string. onTheDisc answers an empty relative with an empty path, which
// is right for a file that is not there and wrong for the root itself: the
// copy was handed nothing, walked nothing, found nothing, and said "There is
// nothing in that folder to copy" about a disc with the game sitting on it.
//
// So no folder means the disc. Found on a real disc on 2026-11-05, by case 7.
function theGamesFolder(discFolder, folder) {
    return folder && String(folder).length > 0
        ? onTheDisc(discFolder, folder)
        : String(discFolder || "");
}

// Three different acts wearing one button, and which it is was already decided
// by whatToDoWith: this says where the thing to do it to actually lives. Kept
// apart from the doing so that it can be checked without running anything.
function whatPressingItDoes(game, where, discFolder) {
    if (!game) {
        return null;
    }

    // Already on the machine. Play what is installed, from where it is
    // installed, and do not offer to install over the top of a save game.
    if (where) {
        return { act: "play", run: where.exe, from: where.from || where.dir, args: where.args || "" };
    }

    if (game.runs && String(game.runs).length > 0) {
        return {
            act: "install",
            run: onTheDisc(discFolder, game.runs),
            from: theGamesFolder(discFolder, game.folder)
        };
    }

    // Nothing to install, so it gets copied off the disc and played from
    // where it landed. A game run from the disc cannot save: the disc is read
    // only, and the first time it tries to write a save it either fails or
    // silently writes nowhere.
    return { act: "copy", run: theGamesFolder(discFolder, game.folder), from: "" };
}

// What an add-on's button runs, or nothing when it must not be pressed yet.
//
// Asked here as well as drawn dead in the page, because a dead button somebody
// clicks anyway is still a click, and a patch run before its game half-applies
// to nothing and leaves no sign that it did.
function whatAnAddOnRuns(addOn, gameIsInstalled, discFolder) {
    if (!addOn || !canRunAddOnYet(gameIsInstalled)) {
        return null;
    }

    return onTheDisc(discFolder, addOn.runs);
}

// ===========================================================================
// The patches fold into one Update button.
//
// A disc with four patches showed four buttons, and the person holding it
// had to know to press them oldest first: that ordering lived in a sort
// function and a hope. The owner settled it on 2026-11-09: one button runs
// the chain in order by itself, and everything that is not a patch keeps a
// button of its own. Patches the installer already covers never reach this
// file at all, the disc was written without them on the menu.
// ===========================================================================

// The patches of a game in the order they run: the front half of
// addOnsInOrder, which already puts them first and earliest first.
function theUpdateChain(addOns) {
    var ordered = addOnsInOrder(addOns || []), chain = [], i;

    for (i = 0; i < ordered.length; i++) {
        if (ordered[i].name.indexOf("Update ") === 0) {
            chain.push(ordered[i]);
        }
    }

    return chain;
}

// Everything that is not a patch, in the order somebody chose.
function theOtherAddOns(addOns) {
    var ordered = addOnsInOrder(addOns || []), others = [], i;

    for (i = 0; i < ordered.length; i++) {
        if (ordered[i].name.indexOf("Update ") !== 0) {
            others.push(ordered[i]);
        }
    }

    return others;
}

// What the one button says: the version the chain ends at, without the
// build number, which is bookkeeping nobody updates "to". Nothing when
// there is no chain and no button.
function whatTheUpdateButtonSays(addOns) {
    var chain = theUpdateChain(addOns), last, cut;

    if (chain.length === 0) {
        return null;
    }

    last = String(chain[chain.length - 1].name).substring("Update ".length);
    cut = last.indexOf(" (");

    if (cut > 0) {
        last = last.substring(0, cut);
    }

    return last.length > 0 ? "Update to " + last : "Update";
}

// What hovering the button says: the whole chain, in the order it runs.
function whatTheUpdateChainIs(addOns) {
    var chain = theUpdateChain(addOns), names = [], i;

    for (i = 0; i < chain.length; i++) {
        names.push(chain[i].name);
    }

    return names.join(", then ");
}

// The one command line that runs the whole chain in order, or nothing
// while the game is not installed, the same gate every add-on obeys.
//
// cmd does the sequencing, so the menu fires it and has no further part,
// the way it starts everything else: each installer is waited for by cmd,
// not by this page, and && stops the chain at the first patch whose own
// installer refuses. /s so the outer quotes come off exactly once however
// many quotes the paths add.
function theUpdateCommand(addOns, gameIsInstalled, discFolder) {
    var chain = theUpdateChain(addOns), paths = [], i;

    if (chain.length === 0 || !canRunAddOnYet(gameIsInstalled)) {
        return null;
    }

    for (i = 0; i < chain.length; i++) {
        paths.push('"' + onTheDisc(discFolder, chain[i].runs) + '"');
    }

    return 'cmd /s /c "' + paths.join(" && ") + '"';
}

// Starts a command line exactly as it stands, for the one button that
// runs more than one thing: startIt quotes a single path, and a composed
// line is already quoted piece by piece. The console window is hidden,
// because the windows worth seeing are the installers' own.
function startTheCommand(line) {
    var shell;
    var preview = whyNothingRuns();

    if (preview) {
        return preview;
    }

    if (!line || String(line).length === 0) {
        return "There is nothing on this disc for that button to start.";
    }

    try {
        shell = new ActiveXObject("WScript.Shell");
    } catch (noShell) {
        return "This machine will not let the menu start anything.";
    }

    try {
        shell.Run(String(line), 0, false);
        return null;
    } catch (wrong) {
        return "That would not start: " + line + " (" + wrong.message + ")";
    }
}

// Whether this is a disc or a preview of one.
//
// A preview stages the menu, the artwork and the music and nothing else: no
// installer, no manual, no extras. Every button therefore points at a file
// that is not there, and pressing one used to produce whatever Windows says
// about a missing path, which reads as the disc being broken rather than as
// the preview doing its job.
//
// A variable rather than a look at DISC, because DISC lives in the page and
// the page cannot be tested: an HTA is invisible to UI Automation, so nothing
// can press its buttons. This file runs under cscript, where there is no page
// at all.
var thisIsADisc = true;

// Said by the page when it is drawing a preview.
function thisIsAPreview() {
    thisIsADisc = false;
}

// Why nothing runs, or null when things do.
function whyNothingRuns() {
    return thisIsADisc
        ? null
        : "This is a preview of the menu. Nothing starts from here, because the disc has not been made yet.";
}

// Why nothing is checked, or null when a check can run.
//
// A preview shows the check button where it will sit on the disc, since the
// corner it sits in can be chosen and nobody should have to build a disc to
// see it. Pressed there it says this, rather than failing to read a list
// that has not been written yet.
function whyNothingIsChecked() {
    return thisIsADisc
        ? null
        : "This is a preview of the menu. There is nothing to check, because the disc has not been made yet.";
}

// Whether a preview shows the check button: only for a disc being made with
// a list to check against, which only a real true says.
function aPreviewShowsTheCheck(disc) {
    return !!disc && disc.checksums === true;
}

// Starts something, and says what went wrong rather than nothing.
//
// Here rather than in the page because the page cannot be tested: an HTA is
// invisible to UI Automation, so nothing can press its buttons. What lives
// here runs under cscript against a real executable.
//
// Returns null when it started, or a sentence for the page to show.
//
// What follows the program is passed after it as it stands: GOG's own launch
// arguments, quoted by GOG already, such as DOSBox's -conf "..\dosbox.conf".
function startIt(what, from, args) {
    var shell;
    var preview = whyNothingRuns();

    if (preview) {
        return preview;
    }

    if (!what || String(what).length === 0) {
        return "There is nothing on this disc for that button to start.";
    }

    // Looked for before anything runs. Handed a path that is not there,
    // Windows answered with "That would not start: ... (0)", a number that
    // means nothing to anybody, which is what the owner met pressing Manual
    // on disc 2 of his set on 2026-11-10.
    if (thereIsNo(what, false)) {
        return "That file is not where the menu expected it: " + what;
    }

    try {
        shell = new ActiveXObject("WScript.Shell");
    } catch (noShell) {
        return "This machine will not let the menu start anything.";
    }

    // The folder it starts in, and then straight back out of it. Left there,
    // the menu itself was standing in the copy of the installer, and Windows
    // will not remove a folder a running program is standing in: Remove the
    // copy took every file and then said "Permission denied" about the
    // folder, the owner's set on 2026-11-10. What was started keeps the
    // folder it was started in either way.
    var was = "";

    if (from && String(from).length > 0) {
        try {
            was = shell.CurrentDirectory;
            shell.CurrentDirectory = from;
        } catch (cannotGoThere) {
            // An installer run from the wrong folder still installs. Not being
            // able to get there is not a reason to refuse to try.
        }
    }

    try {
        // Quoted, because the path has spaces in it more often than not, and
        // not waited for, because the menu has no further part in it.
        shell.Run('"' + what + '"' + (args && String(args).length > 0 ? " " + args : ""), 1, false);
        return null;
    } catch (wrong) {
        return "That would not start: " + what + " (" + wrong.message + ")";
    } finally {
        if (was.length > 0) {
            try {
                shell.CurrentDirectory = was;
            } catch (cannotGoBack) {
            }
        }
    }
}

// Whether a file, or a folder when folder is true, is certainly missing.
// False when it cannot be told, because a machine that will not let the menu
// look should still be allowed to try.
function thereIsNo(path, folder) {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");

        return folder ? !files.FolderExists(String(path)) : !files.FileExists(String(path));
    } catch (cannotLook) {
        return false;
    }
}

// What a game's Manual button opens, from the root of the disc: the game's
// own when it has one. Empty when it has none, on a disc of several games.
//
// The game's own since 2.0.4, asked for by xniwo on discwright#98 and on
// Reddit: on a disc of nine games every game's screen used to offer the one
// manual of the disc, which belonged to none of them.
//
// AND NEVER THE DISC'S on a disc of several games, since 2.0.6. A game with
// none of its own used to offer the disc's on its screen, under a button
// that read as the game's: xniwo, discwright#98, 23 November 2026, the
// disc's manual and extras showing "in every game's sub menu, wherever other
// games have no manuals or extras of their own". The disc's are on the main
// menu, a press away, and a game's screen is about the game alone, which is
// what he asked for on 12 November: "completely separate from any game
// menus". The owner agreed the same day.
//
// On a disc of one game its screen IS the main menu, and the disc's are
// offered there, as rows or, when they are small buttons, in the corner.
function theManualFor(game, disc) {
    if (game && game.manual && String(game.manual).length > 0) {
        return String(game.manual);
    }

    if (!disc || aDiscOfSeveralGames(disc) || theDiscsOwnIsASmallButton(disc.look, "manual")) {
        return "";
    }

    return disc.manual ? String(disc.manual) : "";
}

// The same for Extras.
function theExtrasFor(game, disc) {
    if (game && game.extras && String(game.extras).length > 0) {
        return String(game.extras);
    }

    if (!disc || aDiscOfSeveralGames(disc) || theDiscsOwnIsASmallButton(disc.look, "extras")) {
        return "";
    }

    return disc.extras ? String(disc.extras) : "";
}

// Whether the disc's menu lists more than one game, and so has a main menu
// of its own above the games' screens. A set several games share lists
// every game on every disc, so it counts them all.
function aDiscOfSeveralGames(disc) {
    return !!disc && !!disc.games && disc.games.length > 1;
}

// Whether the disc's own manual and extras are small buttons in the corner
// rather than rows in the main menu's list. Only the one word says so.
function discsOwnAreSmallButtons(look) {
    return !!look && String(look.discsOwn).toLowerCase() === "small";
}

// Whether one of the two is a small button: "manual" or "extras". The disc
// says "small" for both, or the name of the one, since each got a tick of
// its own. Asked with no name it is both or nothing, which is what every
// disc written before that says.
function theDiscsOwnIsASmallButton(look, which) {
    var said = look ? String(look.discsOwn).toLowerCase() : "";

    return said === "small" || (!!which && said === String(which).toLowerCase());
}

// Whether one of the disc's own, as a small button, is on the screen showing.
//
// On the main menu only, which is the list of games on a disc of several and
// the one game's own screen on a disc of one. Never on a game's screen of a
// disc of several: that is the game's, and the disc's manual on it is the
// manual of none of them.
function aSmallButtonForTheDiscsOwnShows(look, where, howManyGames, onTheListOfGames, which) {
    if (!theDiscsOwnIsASmallButton(look, which) || !where || String(where).length === 0) {
        return false;
    }

    return onTheListOfGames || howManyGames < 2;
}

// What the main menu is headed with, or nothing when it is to have no
// heading at all.
//
// The words somebody typed for it when there are any, and otherwise what it
// has always been headed with: the disc's name over a list of games, the
// game's over a disc of one. discwright#98, 12 November, "a separate option
// for Disc Label and Menu Label", and 3 October, "can the text directly
// above the menu buttons be hidden?".
//
// Only for the main menu. A game's own screen on a disc of several is headed
// with the game, always, which the page sees to by not asking here.
function theMainMenusHeading(look, otherwise) {
    if (look && look.headingHidden === true) {
        return "";
    }

    if (look && look.heading && String(look.heading).length > 0) {
        return String(look.heading);
    }

    return otherwise ? String(otherwise) : "";
}

// What a small corner button wears: the rule that makes it a small button,
// and after it how it is just now, "busy", "dead", "off", or nothing.
//
// ALWAYS THE RULE. The buttons were given one shared rule in 2.0.5 where
// each had had its own by name, and the lines that grey the check and the
// music went on setting the whole of what the button wore to "busy" or to
// nothing. So the first time a check finished on a real disc its button
// lost its box and its place together and landed bare in the top left
// corner of the page. Found on a mounted disc on 2026-11-19, by pressing
// it: the page cannot be seen by a test, and every test of it passed.
function whatASmallButtonWears(how) {
    return how && String(how).length > 0 ? "corner " + how : "corner";
}

// Whether the menu's window has no frame, discwright#98: a menu that is all
// picture, with no title bar and no edge. Only the one word says so, so a
// disc with no look at all, which is every disc built before this, keeps
// the window it always had.
function theWindowHasNoFrame(look) {
    return !!look && String(look.frame).toLowerCase() === "none";
}

// How far down the panel its first line starts. 28 pixels, as it always
// was, except under the cross of a menu with no frame: the cross ends 28
// pixels down, which is exactly where the first button began, and with no
// heading between them the two touched. The owner's screenshot, 20
// November 2026, one game, no frame and no heading: the cross sat on the
// corner of Play. Only when the list is under the cross; on the left it is
// the picture that is under it.
function howFarDownTheListStarts(look) {
    return theWindowHasNoFrame(look) && !listIsOnTheLeft(look) ? 40 : 28;
}

// Where a window ends up when it is dragged: as far from where it was as
// the pointer is from where it took hold. Whole pixels, because moveTo
// takes nothing else.
function whereADragLeavesTheWindow(held, pointerX, pointerY) {
    return {
        left: Math.round(held.left + (pointerX - held.x)),
        top: Math.round(held.top + (pointerY - held.y))
    };
}

// Whether a press on this is a press on something that answers for itself:
// a button, a link, a small corner button, or anything inside one. A drag
// that started on a button would move the window and then press the button,
// or press nothing, and either is a button that has stopped being one.
function isSomethingToPress(node) {
    var steps = 0;

    while (node && steps < 12) {
        var tag = String(node.tagName || "").toUpperCase();
        var wears = " " + String(node.className || "") + " ";

        if (tag === "A" || tag === "BUTTON" || tag === "INPUT" || tag === "SELECT"
                || wears.indexOf(" corner ") >= 0 || wears.indexOf(" btn ") >= 0
                || String(node.id || "") === "shut" || String(node.id || "") === "tuck"
                || String(node.id || "") === "bar") {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

// Whether a press at this point across the page lands on a scrollbar: of the
// thing pressed, or of anything it is in.
//
// A menu with no frame is moved by its picture, so a press on anything that
// is not a button takes hold of the window. A list's scrollbar is not a
// button and is not an element either: a press on it reports the list
// itself. xniwo, discwright#98, 23 November 2026, a list of more games than
// show: "with the borderless window frame enabled, I am unable to scroll
// down a game list". Measured in the real menu the same day: four presses
// on the bar's arrow scrolled nothing where they scroll 67 pixels with a
// frame, and dragging its thumb dragged the window.
function isOnAScrollBar(node, pointerX) {
    var steps = 0;

    while (node && steps < 12) {
        if (aBarOfItsOwnIsUnder(node, pointerX)) {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

// A bar is what lies between the end of what an element shows and its own
// right edge, when that is wider than any border: 17 pixels in an HTA.
function aBarOfItsOwnIsUnder(node, pointerX) {
    var shows = Number(node.clientWidth);
    var at;

    if (!(shows > 0)) {
        return false;
    }

    try {
        at = node.getBoundingClientRect();
    } catch (notOnThePage) {
        return false;
    }

    var whereItStarts = Number(at.left) + (Number(node.clientLeft) || 0) + shows;

    return Number(at.right) - whereItStarts >= 12 && pointerX >= whereItStarts && pointerX <= Number(at.right);
}

// Whether the corner has a button that opens the disc in Explorer. Only a
// real true says so, so a disc with no look, or a word in its place, has none.
function thereIsAButtonThatOpensTheDisc(look) {
    return !!look && look.openTheDisc === true;
}

// The top of the disc as Explorer wants it: with its backslash. A drive
// letter and a colon alone means wherever that drive was last left, which
// for a disc is the top anyway and for the folder a preview or a test sits
// in is not.
function theTopOfTheDisc(root) {
    var top = String(root || "");

    if (top.length === 0) {
        return "";
    }

    return top.charAt(top.length - 1) === BACKSLASH ? top : top + BACKSLASH;
}

// Whether a path is certainly a folder. False when it cannot be told.
function isAFolder(path) {
    try {
        return new ActiveXObject("Scripting.FileSystemObject").FolderExists(String(path));
    } catch (cannotLook) {
        return false;
    }
}

// ===========================================================================
// The keyboard.
//
// Arrow keys move between the buttons, Enter presses one, and Esc or
// Backspace goes back: xniwo, discwright#98, 30 November 2026, "control the
// menu with arrow keys and enter", a retro way to work a disc's menu. On
// every disc, with no option, and the mouse works as it always did. Here the
// deciding, which cscript can check; the page does the drawing.
// ===========================================================================

// What a key does: "up", "down", "first", "last", "press", "back", or "" for
// a key the menu leaves alone, Tab among them, which still walks the page as
// Windows does. Home and End did nothing until a disc of fourteen games was
// burned on 16 December 2026: with a long list, the top and the bottom were
// thirteen presses of an arrow away.
function whatAKeyDoes(keyCode) {
    switch (keyCode) {
        case 38:
            return "up";
        case 40:
            return "down";
        case 36:
            return "first";
        case 35:
            return "last";
        case 13:
            return "press";
        case 27:
        case 8:
            return "back";
        default:
            return "";
    }
}

// The small buttons the keys can go to, in the order they visit them, after
// the list's: the music, the check, the disc's manual and extras, opening
// the disc, and the window's own minimise and close.
var SMALL_BUTTONS_THE_KEYS_REACH = ["mute", "sums", "discManual", "discExtras", "openDisc", "tuck", "shut"];

// Whether the keys can go to something on the page: a button of the list, or
// one of the small buttons. Not the words inside a button, nor a link that
// is only text.
function theKeysReach(tagName, className, id) {
    var at;

    if (tagName === "A" && (" " + String(className || "") + " ").indexOf(" btn ") >= 0) {
        return true;
    }

    for (at = 0; at < SMALL_BUTTONS_THE_KEYS_REACH.length; at++) {
        if (id === SMALL_BUTTONS_THE_KEYS_REACH[at]) {
            return true;
        }
    }

    return false;
}

// Whether the keys may land on a button by themselves, when a screen has just
// changed under them: a button of the list, and never Exit. A second press
// of Enter must not close the menu, nor work the small buttons.
function mayBeLandedOn(tagName, id) {
    return tagName === "A" && id !== "chooserExit" && id !== "gameExit";
}

// Which button the keys go to next, as a place in the list of the buttons on
// screen, or -1 when none can be pressed.
//
// pressable says, button by button, whether it can be pressed. A dead button
// is passed over, because landing on one is a key press that does nothing.
// From nowhere, down starts at the top and up at the bottom; past either end
// it comes round to the other, the way a game's own menu does.
function theNextButton(pressable, from, step) {
    var count = pressable.length;
    var at, tried;

    if (count === 0) {
        return -1;
    }

    at = from >= 0 && from < count ? from : (step > 0 ? -1 : count);

    for (tried = 0; tried < count; tried++) {
        at = (at + step + count) % count;

        if (pressable[at]) {
            return at;
        }
    }

    return -1;
}

// Which button Home or End goes to, as a place in the list of the buttons on
// screen, or -1 when there is none: the first or the last button of the list
// that can be pressed. Never a small button of the corner, which come after
// the list's in that order, or End on every menu would land on the cross that
// closes it.
function theButtonAtAnEnd(pressable, ofTheList, last) {
    var at;

    if (last) {
        for (at = pressable.length - 1; at >= 0; at--) {
            if (pressable[at] && ofTheList[at]) {
                return at;
            }
        }

        return -1;
    }

    for (at = 0; at < pressable.length; at++) {
        if (pressable[at] && ofTheList[at]) {
            return at;
        }
    }

    return -1;
}

// Whether a button on screen is one of the list's, not a small one of the
// corner: the list's are the links that wear the button's own class.
function isAButtonOfTheList(tagName, className) {
    return tagName === "A" && (" " + String(className || "") + " ").indexOf(" btn ") >= 0;
}

// ===========================================================================
// The menu's own sounds.
//
// One for going to another button, by the pointer or the arrow keys, and one
// for pressing one: xniwo, discwright#98, 30 November 2026, "add your own
// menu sound effects". Silent unless the disc carries one, the owner's
// choice, so every disc made before is as quiet as it was.
// ===========================================================================

// Whether something pressed is a button that does something: a link of the
// list, a small corner button, or the window's own minimise and close. A
// dead or busy one is not, and makes no sound, because nothing happens.
function isAButtonThatPresses(tagName, className, id) {
    var classes = " " + String(className || "") + " ";

    if (classes.indexOf(" dead ") >= 0 || classes.indexOf(" busy ") >= 0) {
        return false;
    }

    if (tagName === "A" && classes.indexOf(" btn ") >= 0) {
        return true;
    }

    return classes.indexOf(" corner ") >= 0 || id === "shut" || id === "tuck";
}

// Which picture of a moving background comes after this one, and how many
// times it has been round by then, or null when it has played as many times
// as its file says and stays on its last picture. A loop count of nought is
// for ever, as GIF and WebP both mean it.
function thePictureAfter(at, count, roundsDone, loops) {
    if (at + 1 < count) {
        return { at: at + 1, rounds: roundsDone };
    }

    if (loops > 0 && roundsDone + 1 >= loops) {
        return null;
    }

    return { at: 0, rounds: roundsDone + 1 };
}

// When the next picture of a moving background is due, and how long to wait
// for it, given when this one was due and how long it shows. Counted from
// when each was due rather than from when the last was drawn: measured on
// 5 December 2026, waiting the picture's own time after drawing it ran
// xniwo's 100 ms pictures at 109, a tenth slow. A menu that fell more than a
// second behind, a machine that stalled, starts counting again from now
// rather than racing through the pictures it missed.
function theNextPictureIsDue(now, due, shows) {
    if (!due || now - due > 1000) {
        due = now;
    }

    return { due: due + shows, wait: Math.max(10, due + shows - now) };
}

// How loud a player is to play, out of its 100: what the disc asks for when
// that is a whole number from 0 to 100, and what the menu always played at
// when it is anything else, or nothing, as on a disc made before there was a
// choice. xniwo, discwright#98, 8 December 2026: "Volume control for
// music/menu effects within settings".
function theVolume(asked, asItWas) {
    if (typeof asked !== "number" || isNaN(asked) || asked < 0 || asked > 100 || Math.floor(asked) !== asked) {
        return asItWas;
    }

    return asked;
}

// A player for one sound, ready and waiting, or null for none: no sound on
// the disc, or no Windows Media Player on the machine, which leaves the menu
// silent and everything else about it working.
//
// A player of its own for each sound, not the music's: a second Windows Media
// Player was measured under mshta on 1 December 2026 to start a short sound
// 15 milliseconds after it was asked, 40 the first time, and the music went
// on under it.
function aSoundPlayer(where, makeAPlayer, volume) {
    var player;

    if (!where || String(where).length === 0) {
        return null;
    }

    try {
        player = makeAPlayer();
        player.settings.autoStart = false;
        player.settings.volume = theVolume(volume, 80);
        player.URL = String(where);
        return player;
    } catch (noPlayer) {
        return null;
    }
}

// Plays a sound from its start, cutting short the one before: a held arrow
// is a sound for each button, not a queue of them. One that will not play is
// not worth a word.
function playASound(player) {
    if (!player) {
        return;
    }

    try {
        player.controls.stop();
        player.controls.currentPosition = 0;
        player.controls.play();
    } catch (wentWrong) {
    }
}

// Cuts a sound short, when the menu is asked to be quiet.
function stopASound(player) {
    if (!player) {
        return;
    }

    try {
        player.controls.stop();
    } catch (wentWrong) {
    }
}

// How far a list has to scroll to bring a button into sight: negative up,
// positive down, nothing when it is already wholly in sight. The edges are
// where each is on the screen. A button taller than the list is brought to
// the list's top.
//
// Only the list moves. Asked to show the button itself, the page scrolled
// whatever would scroll, the whole page among them, which shifts the menu out
// of its own window although the page says it has no scrollbar.
function howFarToScroll(buttonTop, buttonBottom, listTop, listBottom) {
    if (buttonTop < listTop || buttonBottom - buttonTop > listBottom - listTop) {
        return buttonTop - listTop;
    }

    if (buttonBottom > listBottom) {
        return buttonBottom - listBottom;
    }

    return 0;
}

// Which of the page's ways back is pressed by Esc or Backspace: the first of
// them that is on screen and can be pressed, or -1. On the list of games
// there is none, and going back from there is nothing: Exit is a button of
// its own, and a key that closed the menu by accident would be a worse thing
// than one that did nothing.
function theWayBack(showing, pressable) {
    var at;

    for (at = 0; at < showing.length; at++) {
        if (showing[at] && pressable[at]) {
            return at;
        }
    }

    return -1;
}

// Opens a manual: one file is started with whatever reads it, and a folder,
// which is what a game with several manuals has, is shown in Explorer.
function openAManual(where) {
    if (where && String(where).length > 0 && isAFolder(where)) {
        return openTheFolder(where);
    }

    return startIt(where, "");
}

// Opens a folder in Explorer. Same shape, same reason.
function openTheFolder(where) {
    var preview = whyNothingRuns();

    if (preview) {
        return preview;
    }

    if (!where || String(where).length === 0) {
        return "There is no folder on this disc for that button to open.";
    }

    // Explorer handed a folder that does not exist opens the person's
    // Documents instead, without a word. The owner pressed Extras on disc 2
    // on 2026-11-10 and got his own Documents, "opening something random,
    // which makes no sense". Looked for first, and said plainly.
    if (thereIsNo(where, true)) {
        return "That folder is not where the menu expected it: " + where;
    }

    try {
        new ActiveXObject("WScript.Shell").Run('explorer.exe "' + where + '"', 1, false);
        return null;
    } catch (wrong) {
        return "That folder would not open: " + where + " (" + wrong.message + ")";
    }
}

// Where to offer to copy a game to.
//
// Under the person's own profile, because a game copied somewhere they cannot
// write to is a game that half copies and then stops, and because a game run
// from a folder it cannot write to cannot save, which is the whole reason it
// is being copied off the disc in the first place.
function whereToCopyTo(home, name) {
    return onTheDisc(onTheDisc(String(home || ""), "Games"), folderNameFor(name));
}

// A game's name as a folder Windows will make.
//
// On its own because two places need it and only one of them had it: the
// suggestion above tidied the name, and the folder actually made from the
// one somebody picked did not, so a game with a colon in its name, which is
// most of the ones with a subtitle, could not be copied off the disc at all.
function folderNameFor(name) {
    var tidy = String(name || "Game").replace(/[\/:*?"<>|]/g, " ");

    // Trailing dots and spaces are legal in a string and not in a folder name.
    while (tidy.length > 0 && (tidy.charAt(tidy.length - 1) === "." || tidy.charAt(tidy.length - 1) === " ")) {
        tidy = tidy.substring(0, tidy.length - 1);
    }

    if (tidy.length === 0) {
        tidy = "Game";
    }

    return tidy;
}

// How big to make the window so that all of the stage shows.
//
// resizeTo sets the OUTER size, frame and title bar included, so a window
// asked to be 480 tall has a client area 480 less the title bar, and the
// bottom of a 480 tall stage is under the frame. Measured on a real disc at
// about 38 pixels, which was enough to hide anything at the bottom of the
// panel. Handed what the page is and what it wants, this says what to ask
// for: the difference added on, and never less than was asked for, because
// a client area already bigger than the stage is nothing to shrink.
function sizeToShowAllOf(wantedWidth, wantedHeight, clientWidth, clientHeight) {
    var dw = wantedWidth - clientWidth;
    var dh = wantedHeight - clientHeight;

    if (dw < 0) {
        dw = 0;
    }

    if (dh < 0) {
        dh = 0;
    }

    return { width: wantedWidth + dw, height: wantedHeight + dh };
}

// Which edge the list of buttons sits against, discwright#98, 16 November:
// "positioning the main menu on the left or right", so a logo painted into
// one side of a wallpaper is not under it. Anything but the one word is the
// right, where it has always been, so a disc with no look at all, which is
// every disc built before this, is drawn as it was.
function listIsOnTheLeft(look) {
    return !!look && String(look.listOn).toLowerCase() === "left";
}

// Where the line the disc talks on goes when nobody put it anywhere: the
// bottom corner away from the panel, so the buttons never move when the
// disc says something. Under the buttons the list gave way to it each time,
// Exit rose with the list, and on a panel with no room to give it ran off
// the foot (the test machine, 14 December 2026; the owner's rule of
// 16 December). Three lines' room above the foot, clear of a border when
// there is one and of the small buttons when their row is at the foot.
// Nothing when neither side of the panel has room for words: it stays
// under the buttons then.
function theCornerTheLineTakes(panelLeft, panelWide, bordered, rowAtTheFoot) {
    var edge = bordered ? 40 : 24, foot = bordered ? 60 : 24;
    var onTheLeft = panelLeft, onTheRight = 760 - panelLeft - panelWide;
    var toTheLeft = onTheLeft >= onTheRight;
    var wide = Math.min(400, (toTheLeft ? onTheLeft : onTheRight) - 2 * edge);

    if (wide < 120) {
        return null;
    }

    return {
        left: toTheLeft ? edge : panelLeft + panelWide + edge,
        top: 480 - foot - 48 - (rowAtTheFoot ? 46 : 0),
        width: wide
    };
}

function cornerIsAtTheBottom(look) {
    return !!look && String(look.corner).toLowerCase() === "bottom";
}

// Where one of the small corner buttons goes on the 760 by 480 page.
//
// They sit in a row in a corner AWAY from the list, because they are about
// the window rather than about a game, and the list's own side holds its
// heading at the top and its last button at the bottom. The first is always
// nearest the outside edge when the list is on the right, and the row is
// pushed against the right edge when the list is on the left, so the order
// reads the same either way. A box is 28 with a border of one all round,
// sixteen from the edges and six from its neighbour, which is where the two
// of them have always been on a menu with its list on the right.
//
// On a menu with no frame the window's own cross is in the top right corner,
// 24 wide and 6 from the edge, so a row there stops short of it and of the
// dash beside it. Before that it sat on the cross: the owner, 24 November
// 2026, "button X goes over small buttons". There the row's top is level
// with theirs: see howFarDownTheWindowsButtonsSit.
function whereACornerButtonGoes(look, place, howMany, design) {
    // Where a design put them, when one did: see whereADesignPutsACornerButton.
    if (design && design.corner) {
        return whereADesignPutsACornerButton(design, place, howMany);
    }

    var box = 30;
    var edge = 16;
    var step = box + 6;
    var right = 760 - edge - (theCrossIsInTheCorner(look) ? CLEAR_OF_THE_CROSS : 0);
    var top = cornerIsAtTheBottom(look) ? 480 - edge - box : edge;

    if (theRowSharesTheWindowsCorner(look)) {
        top = WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW;
    }

    return {
        left: listIsOnTheLeft(look)
            ? right - box - step * (howMany - 1 - place)
            : edge + step * place,
        top: top
    };
}

// How much further in from the right a row in the top right corner sits on
// a menu with no frame: the cross is 6 from the edge and 24 wide, the dash
// that minimises 4 from it and 24 wide, and the row keeps 16 from that, so
// it ends 74 from the edge where it ended 16. Sixteen rather than the six
// between the row's own boxes, so the window's two read as a pair of their
// own: xniwo's picture of it, discwright#98, 26 November 2026.
var CLEAR_OF_THE_CROSS = 58;

// Whether a row against the right edge would share the top right corner
// with the cross of a menu with no frame. Only a row whose list is on the
// left is ever against the right edge, so that is the only row it moves.
function theCrossIsInTheCorner(look) {
    return theWindowHasNoFrame(look) && !cornerIsAtTheBottom(look);
}

// Whether the row of small buttons shares the top right corner with the
// cross and the dash of a menu with no frame: no frame, the row at the top,
// and the list on the left, which puts the row against the right edge.
function theRowSharesTheWindowsCorner(look) {
    return theCrossIsInTheCorner(look) && listIsOnTheLeft(look);
}

// How far down the cross, the dash and the row beside them sit when they
// share the top right corner.
//
// Their TOPS are level, not their middles: the owner, 29 November 2026,
// "they should be aligned by the top not the middle, minimize and x stay
// where they are". So the cross and the dash stay at 20, where 2.0.7 first
// put them to centre them on the row, and the row comes down to 20 from 16
// to meet them, although it is 30 tall and they are 23. Before 2.0.7 the two
// sat at 6, fourteen pixels above the row's middle: xniwo, discwright#98,
// 26 November 2026, "Icons don't align very well when 'no window frame' is
// enabled".
var WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW = 20;

// How far down the cross and the dash of a menu with no frame sit: six from
// the top, as a window keeps its own, unless the row of small buttons shares
// their corner.
//
// A row a design put somewhere is not in that corner, whatever the ticks
// say, so then they stay at six. Before that the list's side, which an
// arranged menu otherwise ignores, still moved the cross 14 pixels.
function howFarDownTheWindowsButtonsSit(look, design) {
    if (design && design.corner) {
        return 6;
    }

    return theRowSharesTheWindowsCorner(look) ? WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW : 6;
}

// What to run once a game has been copied, or nothing.
//
// Only when the disc knows exactly one thing to run. Several candidates is a
// question nobody has answered yet, and guessing which of six executables
// starts a game is how somebody ends up running an uninstaller.
function whatToRunAfterCopying(game, destination) {
    if (!game || !game.plays || String(game.plays).length === 0) {
        return null;
    }

    return onTheDisc(destination, game.plays);
}

// What to do once a game has finished copying.
//
// THE DECISION IS HERE AND THE PAGE ONLY ACTS ON IT. All of this used to be
// written out in the page, where no test could reach it, and the cost showed
// the first time it was judged: part 3 of case 7 says the menu copies the
// folder and opens it, and after the press there was nothing left to look at.
// The copy was there and nothing had started, which is two thirds of an
// answer, and whether Explorer ever opened could not be established at all.
// A decision that can be asked the question directly can be judged.
//
// Returns {act, what, say}. act is "stop" when the copy is not whole, "run"
// when the disc knows what starts the game, and "open" when it does not, which
// is the ordinary answer for a folder nobody picked a launcher out of. say is
// a warning to show first, or nothing.
function whatToDoAfterACopy(game, where, bad, stuck, missing) {
    var plays;

    // Not whole, so nothing is started on top of it. A half copied game that
    // runs is worse than one that does not: it fails somewhere later and
    // nobody connects it to the disc.
    if (bad > 0 || missing) {
        return {
            act: "stop",
            what: where,
            say: (missing
                ? "Some of it did not arrive, starting with " + missing + "."
                : bad + " of the files would not copy.")
                + "\n\nIt is in " + where + "."
        };
    }

    plays = whatToRunAfterCopying(game, where);

    return {
        act: plays ? "run" : "open",
        what: plays || where,

        // Said rather than swallowed. A game whose files are still read-only
        // runs and then cannot save, and that is a fault nobody would connect
        // to a disc they copied an hour earlier.
        say: stuck > 0
            ? stuck + " of the copied files are still read-only, so the game may not be able to save."
                + "\n\nRight click the folder, Properties, and clear Read-only: " + where
            : null
    };
}
// Everything that has to be copied, as a flat list with sizes.
//
// Gathered before anything is copied, because the bar needs to know the whole
// before it can say how far along it is, and because a folder that cannot be
// read is better found now than half way through.
function whatThereIsToCopy(files, from, notTheGame) {
    var found = [];

    // A game that is the only thing on a disc sits at the root, beside the
    // menu, the autorun and the checksums. Copying it should not carry those
    // onto somebody's hard disk.
    function oursRatherThanTheirs(name) {
        var at;

        if (!notTheGame) {
            return false;
        }

        for (at = 0; at < notTheGame.length; at++) {
            if (String(name).toLowerCase() === String(notTheGame[at]).toLowerCase()) {
                return true;
            }
        }

        return false;
    }

    function walk(folder, under) {
        var subs, items;

        try {
            items = new Enumerator(folder.Files);
        } catch (cannotRead) {
            return;
        }

        for (; !items.atEnd(); items.moveNext()) {
            if (under.length === 0 && oursRatherThanTheirs(items.item().Name)) {
                continue;
            }

            found.push({
                from: items.item().Path,
                to: under.length > 0 ? under + BACKSLASH + items.item().Name : items.item().Name,
                bytes: items.item().Size
            });
        }

        subs = new Enumerator(folder.SubFolders);

        for (; !subs.atEnd(); subs.moveNext()) {
            if (under.length === 0 && oursRatherThanTheirs(subs.item().Name)) {
                continue;
            }

            walk(subs.item(), under.length > 0 ? under + BACKSLASH + subs.item().Name : subs.item().Name);
        }
    }

    try {
        walk(files.GetFolder(from), "");
    } catch (noSuchFolder) {
        return [];
    }

    return found;
}

// The sum of a list from whatThereIsToCopy.
function howMuchInAll(items) {
    var total = 0;

    for (var at = 0; at < items.length; at++) {
        total += items[at].bytes;
    }

    return total;
}

// Whether a copy finished with everything the same size it started.
//
// Not a hash: a disc menu has no business reading several gigabytes twice, and
// the thing this catches is the copy that stopped half way, which is what
// happens when somebody takes the disc out.
function everythingArrived(files, items, destination) {
    for (var at = 0; at < items.length; at++) {
        var landed = onTheDisc(destination, items[at].to.split(BACKSLASH).join("/"));

        try {
            if (!files.FileExists(landed) || files.GetFile(landed).Size !== items[at].bytes) {
                return items[at].to;
            }
        } catch (cannotTell) {
            return items[at].to;
        }
    }

    return null;
}

// How many letters a name keeps before shortEnoughForAButton cuts it: 26 on
// a button 196 wide, which is the menu as it always was, and as many more or
// fewer as the column chosen makes it wider or narrower. Since 2.0.7, xniwo,
// discwright#98, 26 November 2026, where the column's width became a choice.
// No width, or one no menu could have, is the 26 it always was: the number
// is this program's own, and a page somebody edited still cuts a name
// somewhere.
//
// Any width a menu could have is taken at its word, from the 80 of the
// narrowest list to the 760 of the menu itself. Only the column's own steps
// were, 150 to 300, until a design could make a panel or a list any width.
// Seen on 7 December 2026 with a list 380 wide: "EMBERFALL REMASTERED..." on
// a button with more than half of it empty, under game names twice as long
// written out whole.
function lettersAButtonHolds(look) {
    var wide = look ? Number(look.buttonWidth) : NaN;

    return wide >= 80 && wide <= 760 ? Math.floor(26 * wide / 196) : 26;
}

// A name short enough to sit on a button.
//
// An add-on is named after the file it came from, and a GOG installer's name
// carries its version and its build number: "Grim Fandango Remastered
// Soundtrack 2.0.0.9 (31045)" is fifty characters for a button that is one of
// three. Cut, the buttons are the same size and the list reads as a list.
//
// Cut at a word where there is one, because a name chopped mid-word looks
// like a fault rather than a choice.
function shortEnoughForAButton(name, room) {
    var text = String(name || "");
    var most = room || 26;
    var cut;

    if (text.length <= most) {
        return text;
    }

    cut = text.substring(0, most);

    // Back to the last space, unless that throws most of it away.
    if (cut.lastIndexOf(" ") > most / 2) {
        cut = cut.substring(0, cut.lastIndexOf(" "));
    }

    // Trailing punctuation before an ellipsis reads as a typo.
    while (cut.length > 0 && " .,-(".indexOf(cut.charAt(cut.length - 1)) >= 0) {
        cut = cut.substring(0, cut.length - 1);
    }

    return cut + "...";
}

// ------------------------------------------- a name too long for its button
//
// The owner, 9 December 2026: "if game name is to long maybe it should
// start moving on hover". A name too long for its button is drawn closer,
// and what still does not fit is cut: by the button's dots for a game, by
// shortEnoughForAButton for an add-on. On the button the pointer or the keys
// are on, the whole name now runs along the button and back, so all of it
// can be read. Everywhere else it is cut as it was, and a name that fits
// never moves.

// Still at its start a moment, so the start can be read; along at a reading
// pace until its end shows; still there a little longer; then back to the
// start to go round again.
var A_NAME_RESTS_FIRST = 900;
var A_NAME_RESTS_AT_ITS_END = 1500;
var A_NAME_RUNS_PIXELS_A_SECOND = 40;

// How often a running name is moved on, in milliseconds.
var A_NAME_IS_MOVED_EVERY = 40;

// The room left after a name's end once it has run, so its last letter is
// not against the button's edge.
var A_NAME_ENDS_CLEAR_BY = 10;

// How far a name has run, in whole pixels, so many milliseconds after it
// began, when it has so far to run.
function howFarANameHasRun(ms, far) {
    var running, round, at;

    if (!(far > 0) || !(ms > 0)) {
        return 0;
    }

    running = far / A_NAME_RUNS_PIXELS_A_SECOND * 1000;
    round = A_NAME_RESTS_FIRST + running + A_NAME_RESTS_AT_ITS_END;
    at = ms % round;

    if (at < A_NAME_RESTS_FIRST) {
        return 0;
    }

    if (at < A_NAME_RESTS_FIRST + running) {
        return Math.round((at - A_NAME_RESTS_FIRST) / 1000 * A_NAME_RUNS_PIXELS_A_SECOND);
    }

    return far;
}

// How far a name has to run for its end to show, with room after it, or
// nothing when it fits: the name is wide, and its box shows room of it.
// Two pixels over is a name that fits: the dots of a cut name are wider
// than that, and nobody reads a run of two pixels.
function howFarANameMustRun(wide, room) {
    var over = Math.ceil(wide - room);

    return over > 2 ? over + A_NAME_ENDS_CLEAR_BY : 0;
}

// Whether an element's words are a name that may run: a game's on the
// list, an add-on's, or the patches' one button. Nothing else on a button
// is a name, and the words of the big button are fitted another way.
function isANameThatMayRun(id) {
    return /^(gameRow\d+|addOn\d+|theUpdate)$/.test(String(id || ""));
}

// The words that run: the whole name, when the button shows it cut and
// nothing has been written over the cut since.
function whatARunningNameSays(shows, cut, whole) {
    return whole && cut === shows ? whole : shows;
}

// Written on a name that was cut to fit its button: the whole of it, and
// what it was cut to, so the whole can run and the cut come back. A name
// shown whole, or a button saying something else for the moment, has
// neither.
function rememberTheWholeName(words, whole) {
    if (!words) {
        return;
    }

    if (whole && words.innerText !== whole) {
        words.setAttribute("data-whole", whole);
        words.setAttribute("data-cut", words.innerText);
    } else {
        words.removeAttribute("data-whole");
        words.removeAttribute("data-cut");
    }
}

// What runs a name along its button. One at a time: starting on one button
// puts the last one back first. every(does, ms) repeats does and gives
// something stopEvery stops; now() is the time in milliseconds; and
// measure(words) says how wide a name is and how wide the box it is in, as
// { wide, room }. Handed in, so the page gives it the window's and its
// box's own, and cscript a clock and a ruler of its own.
//
// The name runs in a box of its own, as wide as the inside of its button
// and cutting off what it does not show, so its start goes out of sight
// where every name on the list starts. Seen on the test machine on 9
// December 2026: run along the button itself, a name went right up to the
// button's left edge and stopped ten pixels short of its right one.
//
// Measured in that box too. Without it, on a button that cuts with its
// dots, a name says it is only as wide as what shows: seen in the real menu
// the same day, a name 256 wide answered 169, and never ran.
//
// It puts everything back as it was when it stops, and stops by itself
// when its button goes, or when somebody else writes on the button: a name
// running when the screen was drawn again would otherwise put back words
// from before.
//
// The pointer starts it again at every pixel it moves on its button, so a
// name found to fit is not measured again while the button still shows it:
// an add-on's whole name would otherwise be written in and taken out again
// under the pointer at every pixel.
function aNameRunner(every, stopEvery, now, measure) {
    var on = null, fits = null;

    function theNameOn(button) {
        var all = button && button.getElementsByTagName ? button.getElementsByTagName("span") : null;

        return all && all.length > 0 && isANameThatMayRun(all[0].id) ? all[0] : null;
    }

    // Top, so its words sit on the line where they sat: a box that cuts
    // what it holds otherwise stands on the line by its bottom edge.
    function boxedIn(words, boxed) {
        words.style.display = boxed ? "inline-block" : "";
        words.style.width = boxed ? "100%" : "";
        words.style.overflow = boxed ? "hidden" : "";
        words.style.verticalAlign = boxed ? "top" : "";
        words.style.textIndent = "";
    }

    function stop() {
        var was = on;

        fits = null;

        if (!was) {
            return;
        }

        on = null;
        stopEvery(was.timer);
        boxedIn(was.words, false);

        if (was.says !== was.shows && was.words.innerText === was.says) {
            was.words.innerText = was.shows;
        }
    }

    function moveOn() {
        if (!on) {
            return;
        }

        if (!(on.button.offsetWidth > 0) || on.words.innerText !== on.says) {
            stop();
            return;
        }

        on.words.style.textIndent = -howFarANameHasRun(now() - on.began, on.far) + "px";
    }

    function start(button) {
        var words, shows, says, size, far;

        if (on && on.button === button) {
            return;
        }

        if (fits && fits.button === button && fits.words.innerText === fits.shows) {
            return;
        }

        stop();
        words = theNameOn(button);

        if (!words || !(button.offsetWidth > 0)) {
            return;
        }

        shows = words.innerText;
        says = whatARunningNameSays(shows, words.getAttribute("data-cut"), words.getAttribute("data-whole"));

        if (says !== shows) {
            words.innerText = says;
        }

        boxedIn(words, true);
        size = measure(words);
        far = howFarANameMustRun(size.wide, size.room);

        if (!(far > 0)) {
            boxedIn(words, false);

            if (says !== shows) {
                words.innerText = shows;
            }

            fits = { button: button, words: words, shows: shows };
            return;
        }

        on = { button: button, words: words, shows: shows, says: says, far: far, began: now(), timer: null };
        on.timer = every(moveOn, A_NAME_IS_MOVED_EVERY);
    }

    return {
        start: start,
        stop: stop,
        moveOn: moveOn,
        running: function () { return on ? on.button : null; }
    };
}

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

// What the one big button says on a disc of a set.
//
// "Install, disc 2 of 3" and nothing about copying, because from the
// person's side that is what it does: the copying is how the install works
// rather than what they came to do. "Install" alone once every file is in
// the folder, and "Play" once the game is on the machine.
// verb is what the game's own button would say on one disc, "Install" for
// a game with an installer and "Copy and play" for a folder of files, so a
// folder of files split across discs says "Copy and play, disc 1 of 2" and
// not something about installing that never happens.
function restoreButtonSays(scan, discIn, discsInSet, installed, verb) {
    if (installed === true) {
        return "Play";
    }

    if (scan && scan.complete) {
        return verb || "Install";
    }

    // No comma: "Install disc 1 of 2", one thing to do, the way the owner
    // read it on 2026-11-10 and asked for it.
    return (verb || "Install") + " disc " + (discIn > 0 ? discIn : 1) + " of " + discsInSet;
}

// Opens the tray the disc is in, so that "put disc 2 in" arrives with the
// drive already open and disc 1 already out. Through Windows Media Player's
// control, which has been on every Windows since XP and is the one eject
// a script can ask for without a console. False when it could not, which
// is not a failure: the person opens the tray themselves, as before.
function ejectTheDisc(discRoot) {
    var letter = String(discRoot || "").substring(0, 2).toUpperCase();
    var player, drives, i, drive;

    if (!/^[A-Z]:$/.test(letter)) {
        return false;
    }

    try {
        player = new ActiveXObject("WMPlayer.OCX");
        drives = player.cdromCollection;

        for (i = 0; i < drives.count; i++) {
            drive = drives.item(i);

            if (String(drive.driveSpecifier).toUpperCase() === letter) {
                drive.eject();
                return true;
            }
        }
    } catch (noPlayer) {
    }

    return false;
}

// Whether a process of that name is running, which is how the menu knows
// the installer it started is still going. By name rather than by the
// process it started, because a GOG installer asks for elevation and the
// elevated process is not the one the menu was handed.
function installerIsRunning(exeName) {
    var wmi, found;

    try {
        wmi = wmiFor("cimv2");
        found = wmi.ExecQuery("SELECT ProcessId FROM Win32_Process WHERE Name = '" + String(exeName).replace(/'/g, "''") + "'");

        return found.Count > 0;
    } catch (cannotAsk) {
        return false;
    }
}

// When the menu stops waiting for the installer: once it has been seen
// running and is gone, or after five looks without ever seeing it, which
// is an installer that refused to start or finished inside ten seconds.
function whenTheInstallerIsDone(seenRunning, running, polls) {
    return !running && (seenRunning || polls >= 5);
}

// The line under the buttons while the installer runs, and after.
function whatInstallingSays(name) {
    return "Installing " + name + ". This menu waits for the installer and says when it is done.";
}

// copyBytes and folder say what the set left on the hard drive, when it
// left anything: the whole game, copied off the discs so that it could be
// installed. Installed, it is not needed any more, and the line says so
// beside a button that removes it. Nothing is removed without that press.
function whatTheInstallerLeft(installed, name, copyBytes, folder) {
    if (!installed) {
        return "The installer closed, and " + name + " is not on this machine. Install runs it again.";
    }

    if (copyBytes > 0 && folder) {
        return name + " is installed. Play starts it. The " + bytesInWords(copyBytes)
            + " copied to " + folder + " is not needed any more.";
    }

    return name + " is installed. Play starts it.";
}

// A size the way a person says it. Whole numbers of MB, one decimal of GB.
function bytesInWords(bytes) {
    if (bytes >= 1073741824) {
        return (Math.round(bytes / 107374182.4) / 10) + " GB";
    }

    if (bytes >= 1048576) {
        return Math.round(bytes / 1048576) + " MB";
    }

    if (bytes >= 1024) {
        return Math.round(bytes / 1024) + " KB";
    }

    return bytes + " bytes";
}

function removeTheCopyButtonSays(bytes) {
    return "Remove the copy, " + bytesInWords(bytes);
}

// Whether a folder is one this menu made and may remove: a drive root is
// not, the person's profile is not, and nothing is unless it is named the
// way the menu names one, "<game> installer" anywhere below a drive, or a
// folder directly under Games, where menus before 2026-11-10 put them. The
// guard between a button and somebody's files.
function mayRemoveTheCopy(dir) {
    var parts = String(dir || "").split("/").join(BACKSLASH).split(BACKSLASH);
    var last;

    while (parts.length && parts[parts.length - 1] === "") {
        parts.pop();
    }

    if (parts.length < 2) {
        return false;
    }

    last = parts[parts.length - 1];

    if (/ installer$/i.test(last) && last.length > " installer".length) {
        return true;
    }

    return parts.length >= 3 && parts[parts.length - 2].toLowerCase() === "games" && last.length > 0;
}

// Moves this program's own working folder out of dir when it is in it, to
// the folder above. Windows will not remove a folder a running program is
// standing in, and "Permission denied" about a folder already emptied is
// what the owner met on 2026-11-10. startIt no longer leaves the menu
// standing there; this is the second lock on the same door.
function stepOutOf(dir) {
    var shell, here, there, cut;

    try {
        shell = new ActiveXObject("WScript.Shell");
        here = String(shell.CurrentDirectory).toLowerCase();
        there = String(dir).toLowerCase();

        while (there.length > 3 && there.charAt(there.length - 1) === BACKSLASH) {
            there = there.substring(0, there.length - 1);
        }

        if (here === there || here.indexOf(there + BACKSLASH) === 0) {
            cut = String(dir).replace(/[\\\/]+$/, "").lastIndexOf(BACKSLASH);
            shell.CurrentDirectory = cut > 2 ? String(dir).substring(0, cut) : String(dir).substring(0, 3);
            return true;
        }
    } catch (cannotTell) {
    }

    return false;
}

// How much is in a folder, or 0 when it is not there.
function bytesIn(files, dir) {
    try {
        return files.FolderExists(dir) ? files.GetFolder(dir).Size : 0;
    } catch (cannotTell) {
        return 0;
    }
}

// Removes the copy, and says what went wrong rather than nothing. Forced,
// because the files came off a CD and are read-only.
function removeTheCopy(files, dir) {
    if (!mayRemoveTheCopy(dir)) {
        return "That is not a folder this menu made, so it is left alone: " + dir;
    }

    stepOutOf(dir);

    try {
        if (files.FolderExists(dir)) {
            files.DeleteFolder(dir, true);
        }

        return files.FolderExists(dir) ? "Some of it would not go. It may still be open in the installer: " + dir : null;
    } catch (wrong) {
        return "The copy could not be removed: " + wrong.message;
    }
}

// One sentence about where the set stands, for the line under the buttons.
//
// It ends on what to do next rather than on a fact: "Now put disc 2 in" is
// the same information as "still needed: disc 2", said to somebody standing
// at a drive with a disc in their hand.
//
// busy says what is happening right now, when something is: copying is
// "3 of 9", joining is a file name, wanting is the disc being waited for.
function restoreSentence(scan, discIn, busy, folder) {
    var rest, i, line;

    busy = busy || {};

    if (busy.joining) {
        return "Putting " + busy.joining + " back together. On a large file this takes a few minutes.";
    }

    // Where it is going, named while it goes. The owner on 2026-11-10: "I
    // had no idea where it will be copied", and on somebody else's machine
    // it would be stranger still.
    // And how far, when the page knows: "file 2 of 2" sat still under a bar
    // the owner wanted a number beside on 2026-11-10.
    if (busy.copying) {
        return "Copying file " + busy.copying + " off this disc" + (folder ? " into " + folder : "")
            + (typeof busy.percent === "number" ? ", " + busy.percent + "%" : "") + ".";
    }

    // A disc just finished, said for a moment before the tray opens.
    if (busy.copied) {
        return busy.copied;
    }

    if (busy.wanting) {
        return "Put disc " + busy.wanting + " in. This carries on by itself once it is there.";
    }

    if (!scan || !scan.total) {
        return "This disc says it is part of a set, but its list of files is missing.";
    }

    if (scan.complete) {
        return "Every file is here" + (folder ? ", in " + folder : "") + ". Install runs the installer from there.";
    }

    if (scan.pending && scan.ok === scan.total) {
        return "Every file is here. "
            + (scan.pending === 1
                ? "One file was cut to fit and still has to be put back together."
                : scan.pending + " files were cut to fit and still have to be put back together.");
    }

    if (scan.ok === 0 && scan.bad === 0) {
        line = "Nothing is copied yet.";
    } else {
        line = scan.ok + " of " + scan.total + " files copied so far.";

        if (scan.bad > 0) {
            line += " " + scan.bad + " copied badly and will be done again.";
        }
    }

    rest = [];

    for (i = 0; i < scan.need.length; i++) {
        if (scan.need[i] !== discIn) {
            rest.push(scan.need[i]);
        }
    }

    if (scan.need.length > rest.length) {
        // This disc is one of the ones wanted.
        if (rest.length === 0) {
            line += " Install copies this disc and finishes.";
        } else if (rest.length === 1) {
            line += " Install copies this disc, then asks for disc " + rest[0] + ".";
        } else {
            line += " Install copies this disc, then asks for the rest: discs " + rest.join(", ") + ".";
        }
    } else if (scan.need.length === 1) {
        line += " Now put disc " + scan.need[0] + " in.";
    } else if (scan.need.length > 1) {
        line += " Still to come: discs " + scan.need.join(", ") + ".";
    }

    return line;
}

// How far the bar is along while a file copies.
//
// Nothing on a disc can see inside a copy that is happening: robocopy sizes
// the destination to its full length the moment it starts, so the file's
// size says nothing, and on the first real set the bar sat at nothing for
// four minutes under "Copying file 1 of 1" and then the disc was done. The
// same estimate the whole menu uses, then: the bytes finished, plus the
// seconds on the current file at the rate measured so far, and a guess of
// 8x CD before anything has been measured. Never 100.
//
// progress is what copyTheSetDisc says: done, all, startedAt in
// milliseconds and rate in bytes a second. now is the clock, handed in so a
// test can hold it still.
//
// UNLESS IT IS KNOWN. Since 2026-11-12 the copy asks Windows how many bytes
// robocopy has read (bytesReadSoFar), and when it has an answer the page is
// handed it as read, with the size of the file in flight as bytes. Then the
// number is exact: the files done, and as much of this one as has been read.
// Still never 100, for the same reason.
function restoreBarPercent(progress, now) {
    if (typeof progress.read === "number" && progress.read >= 0 && progress.all > 0) {
        var read = progress.read;

        if (typeof progress.bytes === "number" && read > progress.bytes) {
            read = progress.bytes;
        }

        var exact = Math.floor(((progress.done + read) * 100) / progress.all);

        return exact > 99 ? 99 : (exact < 0 ? 0 : exact);
    }

    var seconds = progress.startedAt > 0 ? Math.max(0, (now - progress.startedAt) / 1000) : 0;

    return percentDone(progress.done, seconds, progress.rate || startingRate(), progress.all);
}

// What the install page says before a set copies anything: where the
// installer is put back together, how much room that needs, and that the
// game's own installer asks about the game afterwards.
//
// A PAGE OF ITS OWN, since 2026-11-10, the owner's design after installing
// his Hollow Knight set: "since we have no idea to which PC the disc will be
// inserted, it should always ask where to install, like it was back in the
// day". The first answer was an OK / Cancel box, where Cancel had to mean
// "somewhere else", and the box said "copied" about something everybody
// thinks of as installing. There are two "where" questions for a set and
// this is the first of them: where the installer is joined. The game's own
// installer asks the second, so the page says so, or the same question would
// seem to come twice.
//
// scan is setScan's answer for that folder, free is the bytes free on its
// drive or -1 when that cannot be told, and discs is how many the set has.
// Returns {headline, says, go, note, short}: short is true when the drive
// cannot hold what is needed.
//
// onDiscs is given on a set several games share, and is the discs this game
// is on. "Comes on 3 discs" is true of the set there and not of the game,
// which may be on two of them, so it says which.
function installPageSays(name, folder, needBytes, free, scan, discs, onDiscs) {
    var game = String(name || "This game");
    var short = free >= 0 && free < needBytes;
    var room = "It needs " + bytesInWords(needBytes) + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    var says, go;

    if (scan && scan.complete) {
        says = "A complete copy of the installer is already in " + folder + ". Install runs it from there.";
        go = "Install";
        short = false;
    } else if (scan && scan.ok > 0) {
        says = "Part of the installer is already copied to " + folder + ". Copying carries on there. " + room;
        go = "Copy and install";
    } else {
        says = (onDiscs && onDiscs.length
                ? game + " is on " + discsInWords(onDiscs) + " of this set."
                : game + " comes on " + discs + " discs.")
            + " Its installer is copied off them and put back together in " + folder + ". " + room;
        go = "Copy and install";
    }

    if (short) {
        says += " That is not enough. Change the folder to a drive with more room.";
    }

    return {
        headline: "Where the installer goes",
        says: says,
        go: go,
        note: "Afterwards, " + game + "'s own installer asks where to install the game.",
        short: short
    };
}

// The line while the installer is being started, said before it is.
//
// Starting a 1.2 GB installer is not instant: Windows checks a file that
// size before it lets it run, and the page cannot redraw while it waits. On
// 2026-11-10 the owner looked at "Every file is here. Install runs the
// installer from there." under a grey button for twenty seconds, which reads
// like a button to press, and said a person would think it was stuck.
function startingTheInstallerSays(folder) {
    return "Starting the installer" + (folder ? " from " + folder : "")
        + ". Windows checks a file this size before it runs it, which can take a minute.";
}

// What the folder the installer is joined in is called: the game's name and
// the word installer, so nobody mistakes it for the game itself, and so the
// menu can tell a folder it made from somebody else's when it offers to
// remove the copy.
function installerFolderName(name) {
    return folderNameFor(name) + " installer";
}

// The line under the buttons once a disc of the set is copied, shown for a
// moment before the tray opens. A disc that copies in seconds, because the
// check had just read it and Windows still had it in memory, went straight
// to an open tray and read to the owner as nothing having happened.
function discCopiedSays(number, bytes, nextDisc) {
    return "Disc " + number + " is copied, " + bytesInWords(bytes) + "."
        + (nextDisc ? " Opening the tray for disc " + nextDisc + "." : "");
}

// Where to suggest putting the installer back together.
//
// The fixed drive with the most room, in a folder named after the game and
// the word installer. Not the person's profile and not Program Files: the
// disc goes into machines nobody here has seen, a set is by definition bigger
// than one disc, and Program Files wants an administrator. The name comes
// from the game and nothing else, so every disc of the set proposes the same
// folder without anything being remembered between them. It is only a
// suggestion: the install page shows it and Change folder picks anywhere.
//
// drives is a list of {letter: "D:", free: bytes}, and home is the profile
// folder, the answer when no drive can be read, so this can be worked out
// without a disk in a test.
function restoreFolderFor(home, name, drives, needBytes) {
    var folder = installerFolderName(name);
    var i, best = null;

    for (i = 0; i < drives.length; i++) {
        if (best === null || drives[i].free > best.free) {
            best = drives[i];
        }
    }

    if (best === null) {
        return onTheDisc(String(home || ""), folder);
    }

    return onTheDisc(best.letter + BACKSLASH, folder);
}

// The hard drives on this machine with how much room each has, for
// restoreFolderFor. Fixed drives only: a game put back onto a USB stick
// that is pulled out is a game gone.
function hardDrivesWithRoom(files) {
    var drives = [];
    var each, drive;

    try {
        each = new Enumerator(files.Drives);

        for (; !each.atEnd(); each.moveNext()) {
            drive = each.item();

            try {
                if (drive.DriveType === 2 && drive.IsReady) {
                    drives.push({ letter: String(drive.DriveLetter) + ":", free: drive.FreeSpace });
                }
            } catch (notReady) {
            }
        }
    } catch (noDrives) {
    }

    return drives;
}

// What the whole set needs before it is finished with, which is more than
// the discs hold: a cut file is written out whole while its pieces are all
// still there, so the high point is the set plus the largest finished file.
function setBytesNeeded(rows, joins) {
    var bytes = 0;
    var biggest = 0;
    var i;

    for (i = 0; i < rows.length; i++) {
        bytes += rows[i].bytes;
    }

    for (i = 0; i < joins.length; i++) {
        if (joins[i].bytes > biggest) {
            biggest = joins[i].bytes;
        }
    }

    return bytes + biggest;
}

// ===========================================================================
// A set that several games share.
//
// Since 2026-11-21 several games that do not fit on one disc go onto one set,
// laid down in the order of the list, and every disc's menu lists every one
// of them. Asked for by the owner with three games on the window, which came
// to five discs with a disc or a set each, where three hold them, and with no
// menu that listed them all.
//
// So a game is no longer the whole of its set. It is a share of it, the rows
// under its own folder, and where that share sits decides what its button
// does:
//
//   here        all of it on the disc in the drive. It installs straight
//               from the disc, as on a disc that stands alone.
//   elsewhere   all of it on one other disc. The button says which, asks
//               for it, and carries on by itself once it is in.
//   gathered    spread over discs, or one game with a set to itself, which
//               is how a set always worked: copied off each disc into one
//               folder, put back together, and installed from there.
//
// Nothing here touches the page, like the rest of the set's engine.
// ===========================================================================

// Whether a path in the set is that one or under it, compared the way
// Windows compares names. Nothing is under the empty path: that would make
// every file on the set one game's.
function isAtOrUnder(path, under) {
    var p = String(path || "").toLowerCase();
    var u = String(under || "").toLowerCase();

    return u.length > 0 && (p === u || p.substring(0, u.length + 1) === u + "/");
}

// The numbers of the discs those rows are on, each once, lowest first.
function theDiscsOf(rows) {
    var seen = {};
    var discs = [];
    var i;

    for (i = 0; i < rows.length; i++) {
        if (!seen[rows[i].disc]) {
            seen[rows[i].disc] = true;
            discs.push(rows[i].disc);
        }
    }

    discs.sort(function (a, b) { return a - b; });

    return discs;
}

// One game's share of a set: {rows, joins, discs}.
//
// With one game on the disc, everything that is not the disc's own is that
// game's, as it always was, and nothing is asked of its folder. With
// several, a game's share is what is under its own folder, less what the
// disc says is apart from it: its own manual and extras, which the build
// put on one disc with it. Those are for reading. Counted in, a game whose
// installer is whole on one disc would want a second disc for its artbook
// before it would install.
function aGamesShare(rows, joins, game, howManyGames) {
    var share = { rows: [], joins: [], discs: [] };
    var folder = game && game.folder ? String(game.folder) : "";
    var apart = game && game.apart ? game.apart : [];
    var i;

    function isItsOwn(path) {
        var k;

        if (howManyGames > 1 && !isAtOrUnder(path, folder)) {
            return false;
        }

        for (k = 0; k < apart.length; k++) {
            if (isAtOrUnder(path, apart[k])) {
                return false;
            }
        }

        return true;
    }

    for (i = 0; i < (rows || []).length; i++) {
        if (isItsOwn(rows[i].path)) {
            share.rows.push(rows[i]);
        }
    }

    for (i = 0; i < (joins || []).length; i++) {
        if (isItsOwn(joins[i].path)) {
            share.joins.push(joins[i]);
        }
    }

    share.discs = theDiscsOf(share.rows);

    return share;
}

// Where a game's share is, against the disc in the drive: "here",
// "elsewhere" or "gathered", as the head of this part says.
//
// One game on the disc is always gathered, whatever its rows say, because
// that is the set as it has always been and nothing about it changes.
function whereAShareIs(share, discIn, howManyGames) {
    if (howManyGames <= 1 || !share || share.discs.length !== 1) {
        return "gathered";
    }

    return share.discs[0] === discIn ? "here" : "elsewhere";
}

// Discs in words: "disc 3", "discs 1 and 2", "discs 2 to 4", and with a
// gap in them, which a game's share never has, "discs 1, 3 and 4".
function discsInWords(discs) {
    var i, run = true;

    if (!discs || discs.length === 0) {
        return "";
    }

    if (discs.length === 1) {
        return "disc " + discs[0];
    }

    if (discs.length === 2) {
        return "discs " + discs[0] + " and " + discs[1];
    }

    for (i = 1; i < discs.length; i++) {
        if (discs[i] !== discs[i - 1] + 1) {
            run = false;
        }
    }

    return run
        ? "discs " + discs[0] + " to " + discs[discs.length - 1]
        : "discs " + discs.slice(0, discs.length - 1).join(", ") + " and " + discs[discs.length - 1];
}

// What the one big button says for a game on a set several games share.
//
// Twenty-six characters is what a button holds, so a game on several discs
// says how many and the line under it says which: "Copy and play from discs
// 10 and 11" would be cut in the middle of the one thing it had to say.
function aSharedSetsButtonSays(where, share, scan, installed, verb) {
    var does = verb || "Install";

    if (installed === true) {
        return "Play";
    }

    if (where === "here" || !share || share.discs.length === 0 || (scan && scan.complete)) {
        return does;
    }

    if (where === "elsewhere" || share.discs.length === 1) {
        return does + " from disc " + share.discs[0];
    }

    return does + " from " + share.discs.length + " discs";
}

// The line under the button for a game that is whole on one disc of a set
// several games share. Nothing when that disc is the one in the drive: it
// is then a game on a disc, and those have never needed a line.
function aSharedSetsLineSays(where, share, name) {
    if (where !== "elsewhere" || !share || share.discs.length === 0) {
        return "";
    }

    return String(name || "This game") + " is on disc " + share.discs[0]
        + ", not on this one. The button above asks for it, and carries on by itself once it is in.";
}

// Where a game is, for whoever hovers over its row in the list of games.
function whereAGameIsSays(share) {
    return share && share.discs.length ? "On " + discsInWords(share.discs) : "";
}

// The discs with that file on them, or with anything under that folder.
function whichDiscsHold(rows, path) {
    var held = [];
    var i;

    for (i = 0; i < (rows || []).length; i++) {
        if (isAtOrUnder(rows[i].path, path)) {
            held.push(rows[i]);
        }
    }

    return theDiscsOf(held);
}

// What is said when what a button opens is not on the disc in the drive.
// what is the thing, "The manual of Dead Space". The button is not named: the
// one just pressed is the one meant, and a page that carries the word
// Manual in its script carries it whether or not the disc has a manual.
function itIsOnAnotherDiscSays(what, discs, plural) {
    return what + (plural ? " are on " : " is on ") + discsInWords(discs) + ". Put "
        + (discs.length === 1 ? "disc " + discs[0] : "one of them")
        + " in and press this again.";
}

// And when the disc in the drive holds some of it and other discs the rest,
// which is two extras of one game that landed on two discs.
function someOfItIsElsewhereSays(what, discs) {
    return what + " are spread over " + discsInWords(discs) + ". This opened what the disc in the drive holds.";
}

// The files those add-ons are, as paths in the set: each one's own file,
// and its parts where it has them.
function whatAddOnsAreMadeOf(addOns) {
    var paths = [];
    var i, k;

    for (i = 0; i < (addOns || []).length; i++) {
        paths.push(String(addOns[i].runs));

        for (k = 0; k < (addOns[i].parts || []).length; k++) {
            paths.push(String(addOns[i].parts[k]));
        }
    }

    return paths;
}

// Where those files are in the set: {rows, joins, discs, cut, known}.
//
// cut says one of them was cut to fit, so it is whole on no disc at all and
// runs only from a folder it was put back together in. known is false when
// the list does not have one of them, and then nothing here can be trusted
// to say where anything is.
function whereTheyAreInTheSet(rows, joins, paths) {
    var found = { rows: [], joins: [], discs: [], cut: false, known: (paths || []).length > 0 };
    var i, k, p, wanted, hit;

    function sameName(a, b) {
        return String(a).toLowerCase() === String(b).toLowerCase();
    }

    for (i = 0; i < (paths || []).length; i++) {
        wanted = paths[i];
        hit = false;

        for (k = 0; k < (rows || []).length; k++) {
            if (sameName(rows[k].path, wanted)) {
                found.rows.push(rows[k]);
                hit = true;
            }
        }

        for (k = 0; !hit && k < (joins || []).length; k++) {
            if (sameName(joins[k].path, wanted)) {
                found.joins.push(joins[k]);
                found.cut = true;
                hit = true;

                for (p = 0; p < joins[k].pieces.length; p++) {
                    found.rows = found.rows.concat(theRowsNamed(rows, joins[k].pieces[p]));
                }
            }
        }

        if (!hit) {
            found.known = false;
        }
    }

    found.discs = theDiscsOf(found.rows);

    return found;
}

function theRowsNamed(rows, path) {
    var named = [];
    var i;

    for (i = 0; i < (rows || []).length; i++) {
        if (String(rows[i].path).toLowerCase() === String(path).toLowerCase()) {
            named.push(rows[i]);
        }
    }

    return named;
}

// What the install page says when it is an add-on that has to be fetched
// by itself: spread over discs, with no copy of the game left on this
// machine for it to run from. The same shape installPageSays hands back.
function anAddOnsPageSays(name, folder, needBytes, free, scan, discs) {
    var short = free >= 0 && free < needBytes;
    var room = "It needs " + bytesInWords(needBytes) + (free >= 0 ? ", and that drive has " + bytesInWords(free) + " free." : ".");
    var says = String(name || "This") + " is spread over " + discsInWords(discs)
        + ", so it cannot run from one of them. It is copied off them and put back together in "
        + folder + ". " + (scan && scan.ok > 0 ? "Part of it is there already. " : "") + room;

    if (short) {
        says += " That is not enough. Change the folder to a drive with more room.";
    }

    return {
        headline: "Where it is put back together",
        says: says,
        go: "Copy and install",
        note: "Afterwards, its own installer starts.",
        short: short
    };
}

// A path in quotes for the command line, which is not as simple as putting
// quotes round it. A backslash immediately before a closing quote escapes
// that quote, so a quoted drive root does not mean the root of the drive, it
// means a quote character and everything after it runs on into the same
// argument. Every disc is a drive root, so every real disc hits this.
// Doubling the trailing run is the documented escape.
function setQuote(path) {
    var quote = String.fromCharCode(34);
    var run = 0;
    var i, tail = "";

    for (i = path.length - 1; i >= 0 && path.charAt(i) === BACKSLASH; i--) {
        run++;
    }

    for (i = 0; i < run; i++) {
        tail += BACKSLASH;
    }

    return quote + path + tail + quote;
}

// The command that copies one file of the set off the disc.
//
// robocopy, one call per file, because the disc holds a subset of the game:
// copying the folder would bring AUTORUN, the set file and the icon along
// with it, and the installer has to run in a folder holding nothing but the
// game. /R:1 /W:1 so a scratched file fails in two seconds rather than in a
// million retries, /NJH /NJS because nothing reads its report.
function setCopyCommand(discRoot, dir, relativePath) {
    var parts = String(relativePath).split("/");
    var name = parts[parts.length - 1];
    var sub = [];
    var i;

    for (i = 0; i < parts.length - 1; i++) {
        sub.push(parts[i]);
    }

    var from = sub.length ? onTheDisc(discRoot, sub.join("/")) : discRoot;
    var to = sub.length ? onTheDisc(dir, sub.join("/")) : dir;

    return "robocopy " + setQuote(from) + " " + setQuote(to) + " " + setQuote(name) + " /R:1 /W:1 /NJH /NJS";
}

// The command that puts a cut file back together. copy /b is the whole
// mechanism: it is in Windows, it needs nothing installed, and it is what the
// set file tells somebody to type if they are doing this by hand.
function setJoinCommand(dir, join) {
    var names = [];

    for (var i = 0; i < join.pieces.length; i++) {
        names.push(setQuote(onTheDisc(dir, join.pieces[i])));
    }

    return "copy /b " + names.join("+") + " " + setQuote(onTheDisc(dir, join.path));
}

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

// Finished, rather than merely present: the rename is what says so, and a
// size of nothing is the one case the rename cannot speak for.
function jobIsDone(job) {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");

        return files.FileExists(job.flag) && files.GetFile(job.flag).Size > 0;
    } catch (cannotTell) {
        return false;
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
        reading = files.OpenTextFile(job.flag, 1);
        said = reading.ReadAll();
        reading.Close();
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

// ----------------------------------------------------------- the engine

// Makes a folder and every folder above it.
function makeTheWholePath(files, path) {
    var parent = files.GetParentFolderName(path);

    if (parent && parent.length > 0 && !files.FolderExists(parent)) {
        makeTheWholePath(files, parent);
    }

    if (!files.FolderExists(path)) {
        files.CreateFolder(path);
    }
}

// The size of a file under a folder, or -1 when it is not there, which is
// what setScan asks.
function sizeOfUnder(files, dir) {
    return function (relativePath) {
        try {
            var path = onTheDisc(dir, relativePath);

            return files.FileExists(path) ? files.GetFile(path).Size : -1;
        } catch (cannotTell) {
            return -1;
        }
    };
}

// Takes the read-only off a file that has just been copied.
//
// A file on a CD is read-only, and every way of copying one carries the
// attribute across: robocopy does, and so does FileSystemObject.CopyFile.
//
// WHICH DEFEATS THE WHOLE POINT OF COPYING IT. The comment above
// whatToDoWith says why that button exists: a game run off a disc cannot
// save, because the disc is read-only and the first thing it writes either
// fails or goes nowhere. The copy was read-only too, so a game copied onto
// the machine so that it could save still could not save over anything that
// came off the disc. Three comments in this file knew that files off a CD
// arrive read-only and none of them did anything about it.
//
// Not fatal when it fails: a game that cannot save is worse than a game
// whose attribute would not change, and the copy is there either way.
function makeItWritable(files, path) {
    try {
        var file = files.GetFile(path);

        // Bit 1 is read-only, and it is cleared rather than the whole set
        // being replaced, because hidden and system belong to whoever made
        // the file and are none of this menu's business.
        if (file.Attributes & 1) {
            file.Attributes = file.Attributes - 1;
        }

        return null;
    } catch (wrong) {
        return String(path);
    }
}

// Copies a game off a disc onto the machine, one file at a time, WITHOUT
// holding on to the thread while each one goes.
//
// WHY A JOB AND NOT CopyFile. FileSystemObject.CopyFile does not return
// until the file is there, and a script that has not returned cannot repaint
// its own window. A game that is one large file therefore froze the bar at
// whatever the file before it had reached, and Windows painted the menu with
// the not-responding ghost: the hung-program treatment, on the one screen
// whose entire job is to say that something is happening. Watched on a real
// disc on 2026-11-05, 126 MB in one file, case 7.
//
// The comment this replaces said one file per tick was enough to keep the
// window alive. It is not, and the set restore has known so for longer:
// "a bar that only moves when a file finishes is a bar that never moves on a"
// "disc with one file on it". This is the same machinery that fixed it there,
// finally brought across, so the program has one way of copying rather than
// a good one and a bad one.
//
// work is {files, items, from, destination, say, after}. items is what
// whatThereIsToCopy gathered, from is the folder on the disc they came out
// of, say is called with {copying, done, all, startedAt, rate} as it goes,
// and after with how many files would not copy and how many would not be
// made writable.
function copyAGameOff(work) {
    var sizeOf = sizeOfUnder(work.files, work.destination);
    var state = { at: 0, bad: 0, stuck: 0, done: 0, all: howMuchInAll(work.items), startedAt: 0, samples: [] };

    function next() {
        var one, relative, landing;

        if (state.at >= work.items.length) {
            work.say({ copying: "", done: state.done, all: state.all });
            work.after(state.bad, state.stuck);
            return;
        }

        one = work.items[state.at];

        // The list carries Windows separators because it is read back off a
        // disk; everything that builds a path here speaks in forward slashes.
        relative = String(one.to).split(BACKSLASH).join("/");
        landing = onTheDisc(work.destination, relative);

        state.startedAt = (new Date()).getTime();

        var saying = {
            copying: (state.at + 1) + " of " + work.items.length,
            done: state.done,
            all: state.all,
            startedAt: state.startedAt,
            rate: rateFrom(state.samples, startingRateFor(state.all))
        };

        work.say(saying);

        try {
            makeTheWholePath(work.files, work.files.GetParentFolderName(landing));
        } catch (cannotMake) {
        }

        var job = startAJob(setCopyCommand(work.from, work.destination, relative));

        waitForJob(job, function (code) {
            // Both questions, as the set copy asks them: robocopy says 8 and
            // up for a failure and the size says whether the bytes are there,
            // and neither answer is enough on its own.
            if (code >= 8 || sizeOf(relative) !== one.bytes) {
                state.bad++;
            } else {
                state.done += one.bytes;
                state.samples.push({ bytes: one.bytes, seconds: ((new Date()).getTime() - state.startedAt) / 1000 });

                if (makeItWritable(work.files, landing)) {
                    state.stuck++;
                }
            }

            state.at++;
            next();
        }, howMuchHasBeenRead(job, saying, one.bytes, work.say));
    }

    next();
}
// Copies one disc's share of the set into the folder, one file at a time,
// each started and then waited for.
//
// work is {files, discRoot, dir, rows, discIn, say, after}. say is called
// with {copying: "3 of 9", done: bytes, all: bytes} as it goes, and after
// with how many files would not copy. Both questions are asked of every
// file, because neither answer is enough on its own: robocopy says 8 and up
// for a real failure, and a disc that goes unreadable part way leaves a
// short file that robocopy pre-sized to its full length.
function copyTheSetDisc(work) {
    var mine = setRowsOf(work.rows, work.discIn);
    var sizeOf = sizeOfUnder(work.files, work.dir);
    var state = { at: 0, bad: 0, done: 0, all: 0, startedAt: 0, samples: [] };
    var i;

    for (i = 0; i < mine.length; i++) {
        state.all += mine[i].bytes;
    }

    function next() {
        var row;

        if (state.at >= mine.length) {
            work.say({ copying: "", done: state.done, all: state.all });
            work.after(state.bad);
            return;
        }

        row = mine[state.at];

        // Already here and the right size, from an earlier go at this disc.
        if (sizeOf(row.path) === row.bytes) {
            state.done += row.bytes;
            state.at++;
            next();
            return;
        }

        state.startedAt = (new Date()).getTime();

        var saying = {
            copying: (state.at + 1) + " of " + mine.length,
            done: state.done,
            all: state.all,
            startedAt: state.startedAt,
            rate: rateFrom(state.samples, startingRateFor(state.all))
        };

        work.say(saying);

        try {
            makeTheWholePath(work.files, work.files.GetParentFolderName(onTheDisc(work.dir, row.path)));
        } catch (cannotMake) {
        }

        var job = startAJob(setCopyCommand(work.discRoot, work.dir, row.path));
        var watching = howMuchHasBeenRead(job, saying, row.bytes, work.say);

        // What is copying now, for a stop to end: see theCopyEnds.
        work.running = { job: job, path: onTheDisc(work.dir, row.path) };

        waitForJob(job, function (code) {
            work.running = null;

            if (code >= 8 || sizeOf(row.path) !== row.bytes) {
                state.bad++;
            } else {
                state.done += row.bytes;
                state.samples.push({ bytes: row.bytes, seconds: ((new Date()).getTime() - state.startedAt) / 1000 });

                // The read-only it came off the disc with, taken off, as a
                // game copied off one disc has had since case 7. A folder of
                // game files that came on a set was put back together
                // read-only, so the game it made could not save over
                // anything it shipped with. Nothing is said when it will not
                // go: an installer does not care, and the copy is there.
                makeItWritable(work.files, onTheDisc(work.dir, row.path));
            }

            state.at++;
            next();
        }, function () {
            // Somebody pressed Stop: the copy ends here, the file it was in
            // the middle of goes, and what was copied before it stays.
            if (work.stop && work.stop()) {
                theCopyEnds(work);
                work.say({ copying: "", done: state.done, all: state.all });

                if (work.stopped) {
                    work.stopped();
                }

                return false;
            }

            watching();
            return true;
        });
    }

    next();
}

// Ends the file a set is copying, if one is, and takes away what it left.
//
// Since 2.0.6, the owner's request: a set's copy could not be stopped once
// it began, and closing the menu left robocopy running out of sight. Two
// things have to happen. The job ends: the command around robocopy first,
// so it cannot go on to say robocopy finished, then robocopy. And the file
// goes: robocopy sizes a file to its full length before it writes it, so
// half a file left behind is the right size, and the next Install would
// take it as copied and install from it. Everything copied before it stays,
// and the next Install carries on from there.
function theCopyEnds(work) {
    var running = work && work.running;

    if (!running) {
        return false;
    }

    work.running = null;
    stopAJob(running.job);

    // The file is let go of when robocopy's process has gone, a moment after
    // it is told to. Tried for two seconds.
    var until = (new Date()).getTime() + 2000;

    do {
        try {
            if (!work.files.FileExists(running.path)) {
                return true;
            }

            work.files.DeleteFile(running.path, true);
            return true;
        } catch (stillHeld) {
            waitAMoment(100);
        }
    } while ((new Date()).getTime() < until);

    return false;
}

// A menu with no frame, put out of the way: what minimising is for it.
//
// Since 2.0.6, the owner's request. Windows gives a window with no frame no
// minimise of its own, and the page has no way to ask for one: measured, a
// frameless HTA has no system menu and no minimise box, and Alt+Space does
// nothing. So the window moves off the screen, where Windows itself keeps a
// minimised window, and the desktop is made the window in front, so the
// menu's button on the taskbar is a button to press. Pressing it, or Alt+Tab
// to it, makes it the window in front again, and bringBack puts it where it
// was. Nothing outside the page is started, so nothing can be refused.
function tuckAway(win, shell) {
    win.tuckedAt = { left: win.screenLeft, top: win.screenTop };
    win.moveTo(-32000, -32000);

    try {
        shell.AppActivate("Program Manager");
    } catch (noDesktop) {
        // Out of sight and still in front: pressing the taskbar button then
        // minimises it the ordinary way, and pressing it again brings it
        // back, which is when bringBack puts it where it was.
    }
}

// Where a menu put out of the way was, put back when it is the window in
// front again. Nothing when it was not put away.
function bringBack(win) {
    if (!win.tuckedAt) {
        return false;
    }

    win.moveTo(win.tuckedAt.left, win.tuckedAt.top);
    win.tuckedAt = null;
    return true;
}

// Ends a job started with startAJob: the command it runs in, and whatever
// that command started. The command first, so that when its program ends it
// does not go on to write the flag that says the job finished. Nothing when
// nothing is found, as a job that had just finished.
function stopAJob(job) {
    var ended = 0;

    try {
        var wmi = wmiFor("cimv2");
        var name = String(job.flag).split(BACKSLASH).join("/").split("/").pop();
        var commands = new Enumerator(wmi.ExecQuery(
            "SELECT * FROM Win32_Process WHERE Name = 'cmd.exe' AND CommandLine LIKE '%" + name + "%'"));

        for (; !commands.atEnd(); commands.moveNext()) {
            var command = commands.item();

            try { command.Terminate(); ended++; } catch (goneAlready) { }

            // What it started is looked for once it has gone, not before: a
            // Stop pressed as a copy begins found the command before its
            // robocopy was listed, and the robocopy it had just asked for
            // went on alone and wrote the file the stop takes away. A child
            // keeps its parent's id after the parent has gone, and a command
            // that has gone starts nothing more.
            var children = new Enumerator(wmi.ExecQuery(
                "SELECT * FROM Win32_Process WHERE ParentProcessId = " + command.ProcessId));

            for (; !children.atEnd(); children.moveNext()) {
                try { children.item().Terminate(); ended++; } catch (goneToo) { }
            }
        }
    } catch (cannotAsk) {
    }

    return ended;
}

// Waits without a window to wait in: a short busy pause, for the moment a
// stopped process takes to let go of its file. Under the menu's engine there
// is no Sleep, and under cscript there is.
function waitAMoment(ms) {
    // Called and not looked at: the script host's own methods cannot be
    // read as properties, and asking whether WScript.Sleep is there throws.
    if (typeof WScript !== "undefined") {
        try {
            WScript.Sleep(ms);
            return;
        } catch (noSleep) {
        }
    }

    var until = (new Date()).getTime() + ms;

    while ((new Date()).getTime() < until) {
    }
}

// What a copy does while one file works: about once a second, it asks how
// much robocopy has read and, when that can be told, says the same progress
// again with read and the file's size in it, so the bar is drawn from the
// bytes rather than the clock. Every other look, because a look comes every
// 400 ms and a WMI question is not free.
function howMuchHasBeenRead(job, saying, bytes, say) {
    var looks = 0;

    return function () {
        looks++;

        if (looks % 2 !== 0) {
            return;
        }

        var read = bytesReadSoFar(job, "robocopy.exe");

        if (read >= 0) {
            say({
                copying: saying.copying,
                done: saying.done,
                all: saying.all,
                startedAt: saying.startedAt,
                rate: saying.rate,
                read: read,
                bytes: bytes
            });
        }
    };
}

// Puts every cut file back together whose pieces are all here, one at a
// time, and deletes the pieces only once the finished file is the right
// size, because a join that half worked and then removed its own evidence is
// the one failure here that cannot be recovered from.
//
// The delete is forced, because a file copied off a CD arrives read-only,
// robocopy carries the attribute over, and DeleteFile without the force flag
// refuses a read-only file. On the first real set the join was perfect and
// both pieces stayed behind, 1.2 GB of them.
//
// work is {files, dir, joins, say, after}. after is called with the names of
// the files that could not be put back together.
function joinThePieces(work) {
    var sizeOf = sizeOfUnder(work.files, work.dir);
    var todo = [];
    var failed = [];
    var i, k, all, join;

    for (i = 0; i < work.joins.length; i++) {
        join = work.joins[i];

        if (sizeOf(join.path) === join.bytes) {
            continue;
        }

        all = true;

        for (k = 0; k < join.pieces.length; k++) {
            if (sizeOf(join.pieces[k]) < 0) {
                all = false;
                break;
            }
        }

        if (all) {
            todo.push(join);
        }
    }

    function next(at) {
        var piece;

        if (at >= todo.length) {
            work.say({ joining: "" });
            work.after(failed);
            return;
        }

        work.say({ joining: todo[at].path });

        waitForJob(startAJob(setJoinCommand(work.dir, todo[at])), function () {
            if (sizeOf(todo[at].path) === todo[at].bytes) {
                for (piece = 0; piece < todo[at].pieces.length; piece++) {
                    try { work.files.DeleteFile(onTheDisc(work.dir, todo[at].pieces[piece]), true); } catch (stillOpen) { }
                }
            } else {
                failed.push(todo[at].path);
            }

            next(at + 1);
        });
    }

    next(0);
}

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

// The words on the menu's own buttons that somebody may change, double
// clicking them on the page a menu is arranged in. Asked for by the owner on
// 11 December 2026, who double clicked a button to rename it and found
// nothing happened. Only what a button says to do: what the menu says while
// it works, "Installing..." and the like, keeps its meaning.
//
// Longest first, so "Copy and play" is found before anything shorter that
// begins it.
var WORDS_A_MENU_SAYS = ["Copy and install", "Copy and play", "Install", "Manual", "Extras", "Play", "Back", "Exit"];

// The menu's buttons that always say the same, by id, with what they say.
var THE_BUTTONS_OWN_WORDS = {
    chooserManual: "Manual", chooserExtras: "Extras", chooserExit: "Exit",
    manual: "Manual", extras: "Extras", back: "Back", gameExit: "Exit"
};

// What a button says, in the words chosen for it: the whole of it when it is
// one of the menu's own words, or the start of it when it begins with one,
// so "Install disc 1 of 2" becomes "Begin disc 1 of 2". Anything else, and
// anything with no words chosen, as it is.
function inTheWordsChosen(says, words) {
    var text = String(says === null || says === undefined ? "" : says), i, own;

    if (!words || typeof words !== "object") {
        return text;
    }

    for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) {
        own = WORDS_A_MENU_SAYS[i];

        if (typeof words[own] === "string" && words[own].length > 0
            && (text === own || text.substring(0, own.length + 1) === own + " ")) {
            return words[own] + text.substring(own.length);
        }
    }

    return text;
}

// Whether what a button says is in words somebody chose for it.
function theWordsWereChosen(says, words) {
    return inTheWordsChosen(says, words) !== String(says === null || says === undefined ? "" : says);
}

// Whether a game's name is one somebody typed: it is no longer the name it
// arrived with, which is kept beside it to look the game up by and which a
// rename never touches.
//
// The menu wrote everything in capitals, whatever was typed. xniwo,
// 12 December 2026, asked for the choice, and the owner settled it without
// one: capitals for what the menu names itself, and what a person typed as
// they typed it.
function aGamesNameWasTyped(game) {
    return !!game && typeof game.match === "string" && game.match.length > 0 && String(game.name) !== game.match;
}

// Whether the heading over the main menu is one somebody typed, and showing.
function theHeadingWasTyped(look) {
    return !!look && look.headingHidden !== true && !!look.heading && String(look.heading).length > 0;
}

// What a style is told about the case of its letters: left alone for what
// was typed, and nothing, which leaves the menu's capitals, for the rest.
function asItWasTyped(typed) {
    return typed === true ? "none" : "";
}

// Which of the menu's own words a button says now, or begins with, chosen
// words or not, or nothing. The page that arranges asks it of a button
// double clicked.
function theOwnWordOf(says, words) {
    var text = String(says === null || says === undefined ? "" : says), i, own, chosen;

    function begins(with_) {
        return text === with_ || text.substring(0, with_.length + 1) === with_ + " ";
    }

    for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) {
        own = WORDS_A_MENU_SAYS[i];
        chosen = inTheWordsChosen(own, words);

        if (begins(own) || begins(chosen)) {
            return own;
        }
    }

    return "";
}
