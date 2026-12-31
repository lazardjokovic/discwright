// ------------------------------------------- the two screens placed apart
//
// The games' screens arranged on their own, apart from the main menu. xniwo,
// discwright#98, 20 December 2026: "Making the Main Menu and Game menu
// positioning completely independent would solve all positioning changes
// when things go out of place between menus."
//
// A design holds the main menu's places as it always did, and may hold a
// second set in onAGame. Whichever screen is showing has its own set in
// front, where the one set always was, and the other waits in onAGame:
// everything that draws a part, measures it, or takes hold of it asks the
// design as before and is told of the screen in sight. gameInFront says the
// two are changed over. A file always has the main menu's in front: see
// theDesignInItsOwnOrder.
//
// And one game's screen may be arranged for that game alone, in ofGames, each
// said by the name the menu knows the game by. On its screen its places come
// to the front the same way, and the main menu's wait where they were:
// oneGameInFront says whose is in front. Never two changed over at once.

// What a screen has of its own. The border, the pictures, the window's own
// buttons and how any button looks are the whole menu's. Where each small
// button sits is a screen's too, which its icon holds beside the picture it
// wears: see theIconPlaces.
var PLACES_OF_A_SCREEN = ["panel", "headingAlign", "headingSize", "headingTurned", "heading", "actions", "exit", "line", "lineIn", "list", "bar", "corner"];

function theScreensArePlacedApart(design) {
    return !!design && !!design.onAGame && typeof design.onAGame === "object";
}

// Each of a screen's places from one thing to another. One that is not said
// is not said there either.
function thePlacesCopied(from, onto) {
    var at, name;

    for (at = 0; at < PLACES_OF_A_SCREEN.length; at++) {
        name = PLACES_OF_A_SCREEN[at];

        if (from[name] === undefined) {
            delete onto[name];
        } else {
            onto[name] = from[name];
        }
    }

    return onto;
}

// Where each small button put somewhere of its own sits, and nothing of what
// it wears. The window's two are left out: they are the window's.
function theIconPlaces(icons) {
    var places = null, at, icon;

    for (at = 0; icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = icons[ICONS_OF_A_MENU[at].name];

        if (!ICONS_OF_A_MENU[at].ofTheWindow && sitsApart(icon)) {
            places = places || {};
            places[ICONS_OF_A_MENU[at].name] = { left: icon.left, top: icon.top };
        }
    }

    return places;
}

// The small buttons wearing what they wear, at other places: those in places
// there, and the rest back in the row. New ones, never the ones handed in.
function theIconsPlaced(icons, places) {
    var placed = null, at, name, icon, to, it;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        name = ICONS_OF_A_MENU[at].name;
        icon = icons ? icons[name] : null;
        to = ICONS_OF_A_MENU[at].ofTheWindow ? icon : places ? places[name] : null;

        if ((icon && icon.picture) || sitsApart(to)) {
            it = {
                picture: icon ? icon.picture : "", pictureLit: icon ? icon.pictureLit : "",
                pictureOff: icon ? icon.pictureOff : "", size: icon ? icon.size : 0
            };

            if (sitsApart(to)) {
                it.left = to.left;
                it.top = to.top;
            }

            placed = placed || {};
            placed[name] = it;
        }
    }

    return placed;
}

// Where in ofGames a game's own places are, or -1 when it has none.
function theOwnPlacesAt(design, game) {
    var all = design && design.ofGames ? design.ofGames : [], at;

    for (at = 0; game && at < all.length; at++) {
        if (all[at].game === game) {
            return at;
        }
    }

    return -1;
}

// Whether what is moved on the screen in sight moves nowhere else.
function thisScreenHasItsOwn(design) {
    return theScreensArePlacedApart(design) || !!(design && design.oneGameInFront);
}

// These places to the front, and what was there handed back. The second box
// of a list both screens share goes with the places it was said beside.
function thePlacesChangedOver(design, theirs) {
    var waiting = thePlacesCopied(design, {});

    waiting.icons = theIconPlaces(design.icons);
    design.icons = theIconsPlaced(design.icons, theirs.icons);
    thePlacesCopied(theirs, design);

    if (design.listOfAGame) {
        waiting.listOfAGame = design.listOfAGame;
    }

    delete design.listOfAGame;

    if (theirs.listOfAGame) {
        design.listOfAGame = theirs.listOfAGame;
    }

    return waiting;
}

function aCopyOfThese(those) {
    var copy = {}, name;

    for (name in those) {
        if (Object.prototype.hasOwnProperty.call(those, name)) {
            copy[name] = those[name];
        }
    }

    return copy;
}

// These places in the colours of those. A panel and a bar hold their colours
// beside their places, and a game's own layout is its places alone: the
// colours are the whole menu's. A panel nobody placed is in the colours it
// comes in, and one that has to say others is put where it comes. The places
// handed in are left as they are.
function inTheColoursOf(places, those) {
    var made = aCopyOfThese(places), comes = { colour: "#060E11", opacity: 58 }, its = those.panel || comes, has = places.panel || comes;
    var wide = typeof PANEL_AS_IT_COMES === "undefined" || PANEL_AS_IT_COMES === null ? 0 : PANEL_AS_IT_COMES.width;

    if ((its.colour !== has.colour || its.opacity !== has.opacity) && (places.panel || wide > 0)) {
        made.panel = aCopyOfThese(places.panel || whereThePanelSits(null, DISC.look, wide));
        made.panel.colour = its.colour;
        made.panel.opacity = its.opacity;
    }

    if (places.bar && those.bar) {
        made.bar = aCopyOfThese(places.bar);
        made.bar.track = those.bar.track;
        made.bar.face = those.bar.face;
    }

    return made;
}

// One game's places changed over with those in front, coming to the front or
// going back. In a new list, so a copy of the design keeps the one it had.
// The colours go along both ways: what was changed on its screen is changed
// for them all.
function oneGamesPlacesChangedOver(design, at, coming) {
    var all = design.ofGames.slice(0), game = all[at].game, shared = design.onAGame || design, waiting, now;

    waiting = thePlacesChangedOver(design, coming ? inTheColoursOf(all[at], shared) : all[at]);
    waiting.game = game;
    all[at] = waiting;
    design.ofGames = all;

    if (coming) {
        return;
    }

    now = inTheColoursOf(design.onAGame || design, waiting);

    if (design.onAGame) {
        design.onAGame = now;
    } else {
        design.panel = now.panel;
        design.bar = now.bar;
    }
}

// The places of the screen in sight brought to the front, and whether that
// changed anything. game is whose screen it is, by the name the menu knows it
// by, and is asked after only on a game's.
function putThePlacesInFront(design, onAGame, game) {
    var own = onAGame && theOwnPlacesAt(design, game) >= 0 ? game : "";
    var shared = onAGame && own === "" && theScreensArePlacedApart(design), inFront;

    if (!design || typeof design !== "object") {
        return false;
    }

    inFront = design.oneGameInFront || "";

    if (inFront === own && (design.gameInFront === true) === shared) {
        return false;
    }

    // Back to the main menu's first, whatever is in front.
    if (inFront !== "") {
        oneGamesPlacesChangedOver(design, theOwnPlacesAt(design, inFront), false);
        delete design.oneGameInFront;
    } else if (design.gameInFront === true) {
        design.onAGame = thePlacesChangedOver(design, design.onAGame);
        delete design.gameInFront;
    }

    if (own !== "") {
        oneGamesPlacesChangedOver(design, theOwnPlacesAt(design, own), true);
        design.oneGameInFront = own;
    } else if (shared) {
        design.onAGame = thePlacesChangedOver(design, design.onAGame);
        design.gameInFront = true;
    }

    return true;
}

// The design with the main menu's places in front, as every file has it. The
// one handed in is left as it is.
function theDesignInItsOwnOrder(design) {
    var copy;

    if (!design || (design.gameInFront !== true && !design.oneGameInFront)) {
        return design;
    }

    copy = aCopyOfThese(design);
    putThePlacesInFront(copy, false);
    return copy;
}

// The second set tidied by the same rules as the first, and nothing in it
// but places. A line nobody placed is said to be under the buttons unless
// the file says otherwise, so both sets always say.
function thePlacesOnAGame(given) {
    var says = thePlacesCopied(given, {}), tidy, places;

    says.icons = theIconPlaces(given.icons);

    if (says.lineIn !== "corner") {
        says.lineIn = "panel";
    }

    tidy = theDesignOf({ design: says }, false);
    places = thePlacesCopied(tidy, {});
    places.icons = theIconPlaces(tidy.icons);
    return places;
}

// The games' own places tidied: each game once, by a name a picture could be
// for as well, and no more of them than a menu holds pictures. The one in
// front has the main menu's waiting in it, and those may say the list's
// second box, which a game's own never does.
function theOwnPlacesOfGames(given, inFront) {
    var all = [], had = {}, at, one, game;

    for (at = 0; Object.prototype.toString.call(given) === "[object Array]" && at < given.length && all.length < MOST_PICTURES; at++) {
        game = given[at] && typeof given[at] === "object" ? theGameAPictureIsFor({ shownOn: "game", game: given[at].game }) : "";

        if (game !== "" && !had["a " + game]) {
            had["a " + game] = true;
            one = thePlacesOnAGame(given[at]);
            one.game = game;

            if (game === inFront && one.list && given[at].listOfAGame) {
                one.listOfAGame = aListsBoxTidied(given[at].listOfAGame);
            }

            all.push(one);
        }
    }

    return all;
}

// One game's screen given places of its own, beginning where it is, or put
// back to the ones the games share. Its places are in front after, if its
// screen is the one in sight.
function layOneGameOut(design, game, itsOwn) {
    var at = theOwnPlacesAt(design, game), inSight = design.oneGameInFront === game || design.gameInFront === true || itsOwn, theirs, one;

    if (itsOwn === (at >= 0) || !game) {
        return design;
    }

    putThePlacesInFront(design, false, "");

    if (itsOwn) {
        theirs = theDesignOf({ design: design }, true);

        if (theScreensArePlacedApart(theirs)) {
            one = theirs.onAGame;
        } else {
            theirs.list = theListsBoxOn(theirs, true);
            one = thePlacesOnAGame(theirs);
        }

        one = thePlacesOnAGame(one);
        one.game = game;
        design.ofGames = (design.ofGames || []).concat([one]);
    } else {
        design.ofGames = design.ofGames.slice(0, at).concat(design.ofGames.slice(at + 1));

        if (design.ofGames.length === 0) {
            delete design.ofGames;
        }
    }

    if (inSight) {
        putThePlacesInFront(design, true, game);
    }

    return design;
}

// The two screens given places of their own, each beginning where it is, or
// put back to one set: the one in front, which is the screen in sight. A game
// laid out on its own keeps what it has, and is no part of either.
function placeTheScreensApart(design, apart) {
    var inFront = design.oneGameInFront || "", own, theirs;

    if (apart === theScreensArePlacedApart(design)) {
        return design;
    }

    if (inFront !== "") {
        putThePlacesInFront(design, false, "");
        placeTheScreensApart(design, apart);
        putThePlacesInFront(design, true, inFront);
        return design;
    }

    own = theDesignInItsOwnOrder(design);

    if (!apart) {
        delete design.onAGame;
        delete design.gameInFront;
        return design;
    }

    theirs = theDesignOf({ design: own }, true);

    // The list may have been somewhere else on a game's screen already.
    theirs.list = theListsBoxOn(theirs, true);
    design.onAGame = thePlacesOnAGame(theirs);
    delete design.listOfAGame;
    return design;
}
