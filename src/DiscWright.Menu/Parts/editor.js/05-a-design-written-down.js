// Text as a design's file holds it: in quotes, with whatever would end them
// or break the line written as its code. Anything past plain ASCII is
// written as a code too, so the file reads the same whatever reads it.
function aQuoted(text) {
    var said = String(text), out = "\"", at, code, hex;

    for (at = 0; at < said.length; at++) {
        code = said.charCodeAt(at);

        if (code === 34 || code === 92) {
            out += String.fromCharCode(92) + said.charAt(at);
        } else if (code < 32 || code > 126) {
            hex = code.toString(16);

            while (hex.length < 4) {
                hex = "0" + hex;
            }

            out += String.fromCharCode(92) + "u" + hex;
        } else {
            out += said.charAt(at);
        }
    }

    return out + "\"";
}

// Anything of a design written down: numbers, yes and no, text, lists and
// the things with names, each key in the order it was given.
function written(value, indent) {
    var inner = indent + "  ", parts = [], key, at;

    if (value === null || value === undefined) {
        return "null";
    }

    if (typeof value === "number") {
        return isFinite(value) ? String(value) : "null";
    }

    if (typeof value === "boolean") {
        return value ? "true" : "false";
    }

    if (typeof value === "string") {
        return aQuoted(value);
    }

    if (Object.prototype.toString.call(value) === "[object Array]") {
        for (at = 0; at < value.length; at++) {
            parts.push(inner + written(value[at], inner));
        }

        return parts.length === 0 ? "[]" : "[\n" + parts.join(",\n") + "\n" + indent + "]";
    }

    for (key in value) {
        if (Object.prototype.hasOwnProperty.call(value, key)) {
            parts.push(inner + aQuoted(key) + ": " + written(value[key], inner));
        }
    }

    return parts.length === 0 ? "{}" : "{\n" + parts.join(",\n") + "\n" + indent + "}";
}

// Which way of writing a design needs: 1 when everything in it was known to
// 2.1.0, 2 when something came with 2.2.0, 3 with 2.3.0, 4 with 2.4.0, and 5
// when something came after. A reader takes what it knows and
// leaves the rest, so 2.1.0 opened a template made here without a word and
// drew it without its moved bar, with its turned picture upright. It refuses
// a format above its own by name, so the file only has to say 2, and says it
// only when it must. MenuDesign.TheFormatItNeeds is the same rule.
//
// What came after 2.1.0: the disc's message with a place of its own, the
// list's own place on a game's screen, the list's bar as a part, a picture
// turned, flipped, see-through or hanging off the menu's edge. What came
// after 2.2.0, which reads 2: the games' screens placed on their own, a
// window's corners cut round, the screens faded, the buttons' letters, ring and push, and a picture on top or kept
// to a screen. After 2.3.0, which reads 3: the lines
// across the pictures, and a picture for one game. After 2.4.0, which reads
// 4: colours for the small buttons, and a panel that fades to one side. Not the install bar's look: an older menu has no bar to wear it.
// Nor the groups: nothing is drawn by them. Nor how big the menu opens, which
// an older one takes from the screen.
var THE_NEWEST_FORMAT = 6;

// Whether any of a design's pictures is for one game alone.
function aPictureIsForOneGame(pictures) {
    var at;

    for (at = 0; at < pictures.length; at++) {
        if (theGameAPictureIsFor(pictures[at]) !== "") {
            return true;
        }
    }

    return false;
}

function theFormatADesignNeeds(says) {
    var at, picture, pictures = says && says.pictures ? says.pictures : [], needs = 1;

    if (!says) {
        return needs;
    }

    // Colours for the games' buttons alone, more than twenty pictures, and a
    // game laid out on its own: 2.5.0 would leave them out.
    if (theSmallButtonsOwn(says.gamesButtons) || pictures.length > 20 || says.ofGames || says.video) {
        return THE_NEWEST_FORMAT;
    }

    // Colours for the small buttons, and a panel that fades to one side.
    if (theSmallButtonsOwn(says.smallButtons) || thePanelFades(says) || thePanelFades(says.onAGame)) {
        needs = 5;
    } else if (aPictureIsForOneGame(pictures)) {
        needs = 4;
    } else if (says.onAGame) {
        needs = 3;
    } else if (says.line || says.listOfAGame || says.bar) {
        needs = 2;
    }

    needs = Math.max(needs, theFormatTheRowsNeed(theRowsOfADesign(), says), theFormatTheRowsNeed(theRowsOfTheButtons(), says.buttons),
        theFormatTheRowsNeed(theRowsOfTheBar(), says.bar), says.onAGame ? theFormatTheRowsNeed(theRowsOfTheBar(), says.onAGame.bar) : 1,
        theFormatTheRowsNeed(theRowsOfADesign(), says.onAGame));

    for (at = 0; at < pictures.length; at++) {
        picture = pictures[at] || {};
        needs = Math.max(needs, theFormatTheRowsNeed(theRowsOfAPicture(), picture));

        if (picture.shownOn === "list" || picture.shownOn === "games") {
            needs = Math.max(needs, 3);
        }

        // Bigger than the menu: 2.5.0 would squeeze it.
        if (picture.width > STAGE_WIDE || picture.height > STAGE_HIGH) {
            return THE_NEWEST_FORMAT;
        }

        if (picture.left < 0 || picture.top < 0
            || picture.left + picture.width > STAGE_WIDE || picture.top + picture.height > STAGE_HIGH) {
            needs = Math.max(needs, 2);
        }
    }

    return needs;
}

// A design as its file holds it. Only what somebody arranged: a part left as
// the menu comes is not written, so a menu nobody touched is a file that
// says nothing and a disc drawn as it always was.
function theDesignWritten(design) {
    var kept = { format: 1 }, tidy = theDesignInItsOwnOrder(design || {});

    if (tidy.border) { kept.border = tidy.border; }
    if (tidy.video) { kept.video = tidy.video; }
    if (tidy.shaped === true) { kept.shaped = true; }
    withTheRowsThatSay(theRowsOfADesign(), kept, tidy);
    if (tidy.panel) { kept.panel = tidy.panel; }
    if (tidy.headingAlign && tidy.headingAlign !== "left") { kept.headingAlign = tidy.headingAlign; }
    if (tidy.headingSize > 0) { kept.headingSize = tidy.headingSize; }
    if (tidy.buttons) { kept.buttons = tidy.buttons; }
    if (tidy.words) { kept.words = tidy.words; }
    if (typeof tidy.menuHeading === "string") { kept.menuHeading = tidy.menuHeading; }
    if (typeof tidy.menuInk === "string") { kept.menuInk = tidy.menuInk; }
    if (tidy.menuFont) { kept.menuFont = tidy.menuFont; }
    if (tidy.menuLook) { kept.menuLook = tidy.menuLook; }
    if (tidy.menuFrame) { kept.menuFrame = tidy.menuFrame; }
    if (theSmallButtonsOwn(tidy.smallButtons)) { kept.smallButtons = theSmallButtonsOwn(tidy.smallButtons); }
    if (theSmallButtonsOwn(tidy.gamesButtons)) { kept.gamesButtons = theSmallButtonsOwn(tidy.gamesButtons); }
    if (tidy.corner) { kept.corner = tidy.corner; }
    if (tidy.windowButtons) { kept.windowButtons = tidy.windowButtons; }
    if (tidy.pictures && tidy.pictures.length > 0) { kept.pictures = tidy.pictures; }
    if (theIconsAsAFileHoldsThem(tidy.icons, true, true)) { kept.icons = theIconsAsAFileHoldsThem(tidy.icons, true, true); }
    if (tidy.heading) { kept.heading = tidy.heading; }
    if (tidy.actions) { kept.actions = tidy.actions; }
    if (tidy.exit) { kept.exit = tidy.exit; }
    if (tidy.line) { kept.line = tidy.line; }
    else if (tidy.lineIn === "corner" || tidy.lineIn === "panel") { kept.lineIn = tidy.lineIn; }
    if (tidy.list) { kept.list = tidy.list; }
    if (tidy.listOfAGame) { kept.listOfAGame = tidy.listOfAGame; }
    if (tidy.bar) { kept.bar = tidy.bar; }
    if (theScreensArePlacedApart(tidy)) { kept.onAGame = thePlacesAsAFileHoldsThem(tidy.onAGame); }
    if (tidy.ofGames) { kept.ofGames = theOwnPlacesAsAFileHoldsThem(tidy.ofGames); }
    if (tidy.progress) { kept.progress = tidy.progress; }
    if (tidy.groups) { kept.groups = tidy.groups; }

    // Beside the design rather than part of it: the app hands it to the
    // background's own framing, the one setting Artwork, music and extras
    // shows as well. See TheBackgroundWhole.FramedIn.
    if (tidy.backgroundKept) { kept.backgroundKept = theBackgroundKeptOf(tidy.backgroundKept); }

    kept.format = theFormatADesignNeeds(kept);

    return written(kept, "");
}

// Each game laid out on its own, as a file holds it.
function theOwnPlacesAsAFileHoldsThem(all) {
    var kept = [], at, places, one, name;

    for (at = 0; at < all.length; at++) {
        places = thePlacesAsAFileHoldsThem(all[at]);
        one = { game: all[at].game };

        for (name in places) {
            if (Object.prototype.hasOwnProperty.call(places, name)) {
                one[name] = places[name];
            }
        }

        kept.push(one);
    }

    return kept;
}

// The games' screens' own places as a file holds them: only what is there.
function thePlacesAsAFileHoldsThem(places) {
    var kept = {}, at, name;

    for (at = 0; at < PLACES_OF_A_SCREEN.length; at++) {
        name = PLACES_OF_A_SCREEN[at];

        if (places[name] && !(name === "headingAlign" && places[name] === "left")) {
            kept[name] = places[name];
        }
    }

    if (places.icons) { kept.icons = places.icons; }

    return kept;
}

// The small buttons as a file holds them: only the ones that say something,
// and of each only what was asked for, what it wears or where it sits.
// A set of icons somebody shares is what they wear and nothing of where
// they sit, so using one does not move a button. name, when given, is what
// each picture is called in the file. Null when nothing is left to say.
function theIconsAsAFileHoldsThem(icons, whatTheyWear, whereTheySit, name) {
    var kept = null, at, icon, says, some, called = name || function (file) { return file; };

    for (at = 0; icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = icons[ICONS_OF_A_MENU[at].name];
        says = {};
        some = false;

        if (icon && whatTheyWear && icon.picture) {
            says.picture = called(icon.picture);
            says.pictureLit = icon.pictureLit ? called(icon.pictureLit) : "";
            says.pictureOff = icon.pictureOff ? called(icon.pictureOff) : "";
            says.size = icon.size || 0;
            some = true;
        }

        if (icon && whereTheySit && sitsApart(icon)) {
            says.left = icon.left;
            says.top = icon.top;
            some = true;
        }

        if (some) {
            kept = kept || {};
            kept[ICONS_OF_A_MENU[at].name] = says;
        }
    }

    return kept;
}

