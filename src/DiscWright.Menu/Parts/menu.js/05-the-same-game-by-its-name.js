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
// disc's Mafia must not start Mafia: Definitive Edition. Warmastered is how
// Darksiders says remastered, and BFG is Doom 3's: with only the old game
// installed the remaster said Play, started the old one, and its Uninstall
// would have taken the old one away. Found on 2 January 2027.
//
// NOT EVERY EDITION WITH AN INSTALLER OF ITS OWN IS HERE. Special Edition,
// Anniversary Edition, Director's Cut and Game of the Year are left out on
// purpose, though the app asks about two such installers in one folder as two
// versions. It compares two files it can see, where one more question costs
// nothing. Here it is GOG's name in the registry against the disc's, and GOG
// leaves those words out of one of the two for one and the same game.
function onlyNamesAnEdition(after) {
    var at = 0;

    if (/(^| )(enhanced|definitive|remastered|remaster|warmastered|bfg|redux|classic|hd)( |$)/.test(after.join(" "))) {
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

