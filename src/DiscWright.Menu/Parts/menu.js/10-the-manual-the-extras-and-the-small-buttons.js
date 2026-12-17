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

