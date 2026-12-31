// ===========================================================================
// Every game on a disc installed in one go.
//
// A disc of six games was six times the same: pick one, press Install, press
// it again on the page that asks, wait, go back, pick the next. So the list
// of games ends in one button more, "Install all", which asks once where they
// go and then does what a person would have done, one game after the other.
//
// What a game that will not install costs is that game and no other: why is
// kept, the next one begins, and it is all said at the end. A game that is on
// the machine is never installed over.
//
// Only the deciding is here. The page presses the buttons.
// ===========================================================================

// Which games of the disc are not on this machine, by their places in the
// list, but no more than enough of them: every one asked about is a walk
// through the registry, and to know whether to offer the button two will do.
//
// Of a game in several versions one is enough: none when any of them is on
// the machine, and otherwise the first in the list. Both builds of one game
// would go over each other.
function theGamesNotInstalled(games, installed, enough) {
    var left = [], rows = theRowsOfTheMainMenu(games), at, all, one, there;

    for (at = 0; at < rows.length && !(enough > 0 && left.length >= enough); at++) {
        all = rows[at].under ? theVersionsUnder(games, rows[at].under) : [rows[at].game];
        there = false;

        for (one = 0; one < all.length && !there; one++) {
            there = !!installed(games[all[one]]);
        }

        if (!there) {
            left.push(rows[at].game);
        }
    }

    return left;
}

// Whether the list ends in the button. One game left has its own screen,
// where Install is what the button says.
function installingAllIsOffered(left) {
    return !!left && left.length > 1;
}

// The order they are installed in: the list's, and on a set the order that
// changes discs least. What the disc in the drive has a part of comes first,
// then by the first disc each begins on. discsOf answers for a game's place
// in the list, and is nothing on a disc that stands alone.
function theOrderTheyAreInstalledIn(left, discsOf, discIn) {
    var order = left.slice(0), at, to, one;

    function comesAt(index) {
        var discs = discsOf(index) || [], has = false, n;

        for (n = 0; n < discs.length; n++) {
            has = has || discs[n] === discIn;
        }

        return has ? 0 : discs[0] || 0;
    }

    // By hand, because the sort of this engine does not keep the order of
    // two that are equal.
    for (at = 1; discsOf && at < order.length; at++) {
        one = order[at];

        for (to = at; to > 0 && comesAt(order[to - 1]) > comesAt(one); to--) {
            order[to] = order[to - 1];
        }

        order[to] = one;
    }

    return order;
}

// Names as a sentence says them, and no more than four of them: the page is
// a column two hundred pixels wide.
function namesInWords(names) {
    var said = names.length > 5 ? names.slice(0, 4).concat([(names.length - 4) + " more"]) : names;

    return said.length < 2 ? said.join("") : said.slice(0, said.length - 1).join(", ") + " and " + said[said.length - 1];
}

// The page before they are installed, as aQuietInstallPageSays has it.
//
// names are the games that go, already how many are on the machine. places
// is where the menu puts them, each {folder, wants, free, whyNot}: wants is
// what the games going there take, or nothing when the disc does not know it
// of every one. windows is how many bring an installer that opens a window of
// its own and asks there, asks whether Windows will ask about any of them,
// and discs whether more than the disc in the drive is wanted.
function installingAllSays(names, already, places, windows, asks, discs) {
    var says = names.length + " games: " + namesInWords(names) + ".", folders = [], wrong = "", at, place;

    if (already > 0) {
        says += already === 1 ? " One more is installed already." : " " + already + " more are installed already.";
    }

    for (at = 0; at < places.length; at++) {
        place = places[at];
        folders.push(place.folder);

        if (place.whyNot) {
            wrong = place.whyNot;
        } else if (place.free >= 0 && place.wants > 0 && place.free < place.wants) {
            wrong = "The drive of " + place.folder + " has " + bytesInWords(place.free) + " free and they need "
                + bytesInWords(place.wants) + ".";
        }
    }

    if (folders.length > 0) {
        says += " They go in " + folders.join(" and ") + ", each in a folder of its own.";
    }

    if (wrong) {
        says += " " + wrong + " Change folder picks another place.";
    } else if (places.length === 1 && places[0].wants > 0 && places[0].known && windows === 0) {
        says += " They need " + bytesInWords(places[0].wants)
            + (places[0].free >= 0 ? ", and that drive has " + bytesInWords(places[0].free) + " free." : ".");
    }

    if (windows > 0) {
        says += windows === 1 ? " One opens its own installer." : " " + windows + " open their own installers.";
    }

    if (discs) {
        says += " Each disc is asked for.";
    }

    return {
        headline: "Install all",
        says: says,
        go: "Install all",
        note: wrong || !asks ? "" : "Windows asks before each one. Installing accepts each game's licence.",
        short: wrong !== ""
    };
}

// A line said while they are installed, with how far through them it is.
function whichOfThemItIs(words, at, of) {
    return words ? (at + 1) + " of " + of + ". " + words : words;
}

// What is said when it is over. went is each game tried, {name, installed,
// says}, says being what its own screen said; of is how many there were, and
// stopped whether somebody ended it before the last.
function whatInstallingAllLeft(went, of, stopped) {
    var there = 0, says, not = [], at, untried = of - went.length;

    for (at = 0; at < went.length; at++) {
        if (went[at].installed) {
            there++;
        } else {
            not.push(went[at]);
        }
    }

    says = there === of ? "All " + of + " games are installed."
        : there === 0 ? "No game was installed."
        : there === 1 ? "1 game was installed."
        : there + " games were installed.";

    for (at = 0; at < not.length && at < 2; at++) {
        says += " " + (not[at].says || not[at].name + " was not installed.");
    }

    if (not.length > 2) {
        says += " " + (not.length - 2) + " more " + (not.length === 3 ? "was" : "were") + " not installed.";
    }

    if (untried > 0) {
        says = (stopped ? "Stopped. " : "") + says + (untried === 1 ? " 1 game is" : " " + untried + " games are") + " still to install.";
    }

    return says;
}
