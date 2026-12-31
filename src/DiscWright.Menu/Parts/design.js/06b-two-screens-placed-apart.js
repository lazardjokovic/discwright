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

// The places of the screen in sight brought to the front, and whether that
// changed anything.
function putThePlacesInFront(design, onAGame) {
    var waiting;

    if (!theScreensArePlacedApart(design) || (design.gameInFront === true) === onAGame) {
        return false;
    }

    waiting = thePlacesCopied(design, {});
    waiting.icons = theIconPlaces(design.icons);
    design.icons = theIconsPlaced(design.icons, design.onAGame.icons);
    thePlacesCopied(design.onAGame, design);
    design.onAGame = waiting;

    if (onAGame) {
        design.gameInFront = true;
    } else {
        delete design.gameInFront;
    }

    return true;
}

// The design with the main menu's places in front, as every file has it. The
// one handed in is left as it is.
function theDesignInItsOwnOrder(design) {
    var copy = {}, name;

    if (!theScreensArePlacedApart(design) || design.gameInFront !== true) {
        return design;
    }

    for (name in design) {
        if (Object.prototype.hasOwnProperty.call(design, name)) {
            copy[name] = design[name];
        }
    }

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

// The two screens given places of their own, each beginning where it is, or
// put back to one set: the one in front, which is the screen in sight.
function placeTheScreensApart(design, apart) {
    var own = theDesignInItsOwnOrder(design), theirs;

    if (apart === theScreensArePlacedApart(design)) {
        return design;
    }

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
