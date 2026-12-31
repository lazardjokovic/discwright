// ===========================================================================
// Several versions of a game under one button.
//
// A game kept in two builds, or a remaster beside the original, was a button
// each on the main menu, as if they were two games. ShaMana999 asked for one
// button for the game, and a button for each installer behind it, on
// 30 December 2026.
//
// Each version stays a game of its own: its own folder, installer, add-ons,
// Play and Uninstall. What is shared is the words of the button they are
// under, which each of them carries, so nothing that installs, copies or
// checks a game had to learn about it.
//
// Only the deciding is here. The page draws the lists.
// ===========================================================================

// The words of the button a game is under, or "" when it has its own.
function theButtonAGameIsUnder(game) {
    return game && typeof game.under === "string" ? game.under : "";
}

// The places in the list of every game under that button.
function theVersionsUnder(games, says) {
    var all = [], at;

    for (at = 0; says && games && at < games.length; at++) {
        if (theButtonAGameIsUnder(games[at]) === says) {
            all.push(at);
        }
    }

    return all;
}

// What the main menu lists, a row each: {game: its place} for a game, and
// {under: the words, game: the first of them} for a button that opens the
// list of its versions, which stands where the first of them would.
//
// One version alone on this disc is a game like any other. And with every
// game of the disc under the one button there is nothing to pick before it,
// so the main menu is the list of versions itself.
function theRowsOfTheMainMenu(games) {
    var rows = [], plain = [], at, says, all;

    for (at = 0; games && at < games.length; at++) {
        says = theButtonAGameIsUnder(games[at]);
        all = theVersionsUnder(games, says);
        plain.push({ game: at });

        if (all.length < 2) {
            rows.push({ game: at });
        } else if (all[0] === at) {
            rows.push({ under: says, game: at });
        }
    }

    return rows.length < 2 ? plain : rows;
}

// The rows of the list behind one of those buttons.
function theRowsOfTheVersions(games, says) {
    var all = theVersionsUnder(games, says), rows = [], at;

    for (at = 0; at < all.length; at++) {
        rows.push({ game: all[at], version: true });
    }

    return rows;
}

// The button whose list a game is on, or "" for a game on the main menu.
function whichListAGameIsOn(games, index) {
    var rows = theRowsOfTheMainMenu(games), says = theButtonAGameIsUnder(gameAt(games, index)), at;

    for (at = 0; at < rows.length; at++) {
        if (rows[at].under && rows[at].under === says) {
            return says;
        }
    }

    return "";
}

// What a version's button says: its name without the words of the button it
// is under, which stand over the list. "Harbour Tales (Remastered)" under
// Harbour Tales is Remastered. The whole name when nothing with a letter in
// it is left, so no button is ever only a number.
function whatAVersionSays(name, under) {
    var text = String(name || ""), own = String(under || ""), rest = text.substring(own.length), inside;

    if (own === "" || text.substring(0, own.length).toLowerCase() !== own.toLowerCase() || !/^[\s\-:,(\[\u2013\u2014]/.test(rest)) {
        return text;
    }

    rest = rest.replace(/^[\s\-:,\u2013\u2014]+/, "").replace(/\s+$/, "");
    inside = /^[(\[]([^()\[\]]*)[)\]]$/.exec(rest);
    rest = inside ? inside[1] : rest;

    return /[A-Za-z\u00C0-\uFFFF]/.test(rest) ? rest : text;
}

// What a row says, whichever it is.
function whatARowSays(row, games) {
    var game = gameAt(games, row.game);

    return row.under ? row.under : row.version ? whatAVersionSays(game.name, theButtonAGameIsUnder(game)) : game.name;
}
