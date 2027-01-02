// ------------------------------------------------- a part kept as a file
//
// Any part of a menu can be kept as a file of its own and used in another
// menu: a border, the panel, the buttons, the small buttons, one picture, or
// the whole arrangement as a template. The owner, 6 December 2026: "people
// should be able to search / upload all parts of the menu not just the full
// templates".
//
// A part is a folder: one small file that says what kind of part it is and
// where things go, and its pictures beside it, named by their names alone.
// The file is the same file a whole design is kept in, with only that part's
// lines in it. Nothing in a part can name a file anywhere but beside itself.

// The kinds there are, as a file says them. The first is what a file that
// says no kind is taken to be, which is what every design file was before.
var KINDS_OF_PART = ["template", "border", "panel", "buttons", "small-buttons", "picture", "icons"];

// What any picture somebody chooses may weigh. The menu gets one made smaller
// when it has to be, so this only keeps out what is no picture at all.
var MOST_A_PARTS_PICTURE_WEIGHS = 200 * 1024 * 1024;

// The last part of a path: the file's own name.
function theNameAlone(path) {
    var said = String(path === null || path === undefined ? "" : path);
    var cut = Math.max(said.lastIndexOf("\\"), said.lastIndexOf("/"));

    return cut < 0 ? said : said.substring(cut + 1);
}

// The folder a file is in, with no slash after it.
function theFolderOf(path) {
    var said = String(path === null || path === undefined ? "" : path);
    var cut = Math.max(said.lastIndexOf("\\"), said.lastIndexOf("/"));

    return cut < 0 ? "" : said.substring(0, cut);
}

// A picture a part names: a picture's name and nothing else. No folder, no
// drive, no two dots, so the only place it can be is beside the part's file.
function aPictureBesideAPart(name) {
    var said = String(name === null || name === undefined ? "" : name);

    return /^[^\\\/:*?"<>|'\r\n]{1,120}\.(png|jpe?g|gif|bmp|webp)$/i.test(said) && said.indexOf("..") < 0 ? said : "";
}

// And a video's name there, by the same rule.
function aVideoBesideAPart(name) {
    var said = aVideoOfTheDesign(name, true);

    return aPictureBesideAPart(said.replace(/\.[^.]*$/, ".png")) ? said : "";
}

// One part of a design as its own file holds it, with the pictures that
// have to go beside it. Null when that part is as the menu comes: there is
// nothing to keep. at is which picture, for a picture.
function aPartToKeep(design, kind, at) {
    var tidy = theDesignOf({ design: theDesignInItsOwnOrder(design || {}) }, true), rows = theRowsOfADesign();
    var says = { format: 1, kind: oneWordOf(kind, KINDS_OF_PART) };
    var whole = says.kind === "template";
    var files = [], named = {}, some = false, each, picture;

    // A file under its own name, or with a number after it when another
    // picture of this part already has that name.
    function beside(file) {
        var name = theNameAlone(file), dot = name.lastIndexOf(".");
        var stem = dot < 0 ? name : name.substring(0, dot), end = dot < 0 ? "" : name.substring(dot);
        var as = name, count = 1;

        while (named["as " + as.toLowerCase()] !== undefined && named["as " + as.toLowerCase()] !== file) {
            count++;
            as = stem + "-" + count + end;
        }

        if (named["as " + as.toLowerCase()] === undefined) {
            named["as " + as.toLowerCase()] = file;
            files.push({ from: file, as: as });
        }

        return as;
    }

    if ((whole || says.kind === "border") && tidy.border) {
        says.border = beside(tidy.border);
        some = true;

        if (tidy.shaped) {
            says.shaped = true;
        }
    }

    // The video is the whole menu's.
    if (whole && tidy.video) {
        says.video = beside(tidy.video);
        some = true;
    }

    // Every setting of one row goes with the part its row says, and with the
    // whole menu: the window's corners with its border, the fade between the
    // screens with the panel they are in.
    for (each = 0; each < rows.length; each++) {
        if ((whole || says.kind === rows[each].part) && aRowSays(rows[each], tidy)) {
            says[rows[each].name] = aRowRead(rows[each], tidy);
            some = true;
        }
    }

    if ((whole || says.kind === "panel") && tidy.panel) {
        says.panel = tidy.panel;
        some = true;
    }

    // How the heading sits goes with the panel it sits in, and so do the
    // heading and what sits under the list when they were put outside it:
    // together they are where the words of the menu are.
    if ((whole || says.kind === "panel") && tidy.headingAlign !== "left") {
        says.headingAlign = tidy.headingAlign;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.headingSize > 0) {
        says.headingSize = tidy.headingSize;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.heading) {
        says.heading = tidy.heading;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.actions) {
        says.actions = tidy.actions;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.exit) {
        says.exit = tidy.exit;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.line) {
        says.line = tidy.line;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.list) {
        says.list = tidy.list;

        if (tidy.listOfAGame) {
            says.listOfAGame = tidy.listOfAGame;
        }

        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.bar) {
        says.bar = tidy.bar;
        some = true;
    }

    // And where all of that is on the games' screens, when it is somewhere else.
    if ((whole || says.kind === "panel") && tidy.onAGame) {
        says.onAGame = thePlacesAsAFileHoldsThem(tidy.onAGame);
        some = true;

        // Where the small buttons sit is their own part's to keep.
        if (!whole) {
            delete says.onAGame.corner;
            delete says.onAGame.icons;
        }
    }

    // And each game's own, which is about that game and so goes with nothing
    // less than the whole.
    if (whole && tidy.ofGames) {
        says.ofGames = theOwnPlacesAsAFileHoldsThem(tidy.ofGames);
        some = true;
    }

    // The install bar sits over the message, so it goes where that goes.
    if ((whole || says.kind === "panel") && tidy.progress) {
        says.progress = tidy.progress;
        some = true;
    }

    if ((whole || says.kind === "buttons") && tidy.buttons) {
        says.buttons = {
            height: tidy.buttons.height,
            gap: tidy.buttons.gap,
            align: tidy.buttons.align,
            picture: tidy.buttons.picture ? beside(tidy.buttons.picture) : "",
            pictureLit: tidy.buttons.pictureLit ? beside(tidy.buttons.pictureLit) : "",
            colour: tidy.buttons.colour,
            opacity: tidy.buttons.opacity,
            edge: tidy.buttons.edge
        };
        wearingWhatTheLettersAndTheRingWore(says.buttons, tidy.buttons);
        some = true;
    }

    if ((whole || says.kind === "buttons") && tidy.gamesButtons) {
        says.gamesButtons = tidy.gamesButtons;
        some = true;
    }

    // What the buttons say goes with how they look.
    if ((whole || says.kind === "buttons") && tidy.words) {
        says.words = tidy.words;
        some = true;
    }

    if ((whole || says.kind === "small-buttons") && tidy.corner) {
        says.corner = tidy.corner;
        some = true;
    }

    if (whole && tidy.windowButtons) {
        says.windowButtons = tidy.windowButtons;
        some = true;
    }

    // What the small buttons wear is a part of its own, "icons", and where
    // each sits goes with where the row is. A template has both.
    each = theIconsAsAFileHoldsThem(tidy.icons, whole || says.kind === "icons", whole || says.kind === "small-buttons", beside);

    if (each) {
        says.icons = each;
        some = true;
    }

    if ((whole || says.kind === "icons") && tidy.smallButtons) {
        says.smallButtons = tidy.smallButtons;
        some = true;
    }

    if (whole || says.kind === "picture") {
        for (each = 0; each < tidy.pictures.length; each++) {
            if (whole || each === at) {
                picture = tidy.pictures[each];
                says.pictures = says.pictures || [];
                picture = wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture);
                says.pictures.push(whole ? picture : forNoOneGame(picture));
                some = true;
            }
        }
    }

    // Which parts are grouped says nothing of the menu by itself, and goes
    // with the whole of it.
    if (whole && tidy.groups) {
        says.groups = tidy.groups;
    }

    // Where the message rests, when what is written here would be taken to
    // mean the other place. It was never said, and a menu kept with its
    // message under the buttons came back with it in the corner.
    if ((whole || says.kind === "panel") && some && !tidy.line && theDesignOf({ design: says }, true).lineIn !== tidy.lineIn) {
        says.lineIn = tidy.lineIn;
    }

    says.format = theFormatADesignNeeds(says);

    return some ? { kind: says.kind, text: written(says, ""), files: files } : null;
}

// A picture kept by itself is for whatever menu it is put on: one still for
// a game of the disc it came from would be put on another disc and never
// seen. A template keeps which game each is for, with all else it holds.
function forNoOneGame(picture) {
    if (picture.shownOn === "game") {
        delete picture.shownOn;
        delete picture.game;
    }

    return picture;
}

// The games' letters, the ring round a lit button, how thick it is and the
// push, carried from one telling of the buttons to another, each only when
// it is said. In one place for the way out to a file and the way back in:
// they were in the design and in neither, so a template kept with its ring
// orange came back with the look's own.
function wearingWhatTheLettersAndTheRingWore(onto, from) {
    withTheRowsThatSay(theRowsOfTheButtons(), onto, from);

    return onto;
}

// A design with a part from a file put into it. said is what the file says,
// already read by whatAFileSays, and folder is where the file is.
//
// Only what the file's kind is about is taken from it, whatever else it
// holds: a border's file cannot move the buttons. Every picture is looked
// for beside the file and nowhere else. And all of it goes through
// theDesignOf, like every design, so no number is off the stage and no
// colour is anything but a colour.
//
// The answer is the new design and the pictures it now names, or the reason
// in refused. The design handed in is not changed.
function aDesignWithAPart(design, said, folder) {
    var given = {}, kind, whole, clean, now, at, took = false, files = [], buttons, picture, rows = theRowsOfADesign();

    function beside(name) {
        var bare = aPictureBesideAPart(name);

        return bare ? folder + "\\" + bare : "";
    }

    if (!said || typeof said !== "object" || Object.prototype.toString.call(said) === "[object Array]") {
        return { refused: "That file is not a part of a menu or a template." };
    }

    if (said.format !== undefined && !(Number(said.format) <= THE_NEWEST_FORMAT)) {
        return { refused: "That was made by a newer DiscWright than this one." };
    }

    kind = oneWordOf(said.kind, KINDS_OF_PART);
    whole = kind === "template";

    if (whole || kind === "border") {
        given.border = beside(said.border);
        given.shaped = said.shaped === true;
    }

    if (whole && aVideoBesideAPart(said.video)) {
        given.video = folder + "\\" + aVideoBesideAPart(said.video);
    }

    for (at = 0; at < rows.length; at++) {
        if (whole || kind === rows[at].part) {
            given[rows[at].name] = said[rows[at].name];
        }
    }

    if (whole || kind === "panel") {
        given.panel = said.panel;
        given.headingAlign = said.headingAlign;
        given.headingSize = said.headingSize;
        given.heading = said.heading;
        given.actions = said.actions;
        given.exit = said.exit;
        given.line = said.line;
        given.lineIn = said.lineIn;
        given.list = said.list;
        given.listOfAGame = said.listOfAGame;
        given.bar = said.bar;
        given.onAGame = said.onAGame;
        given.progress = said.progress;
    }

    if (whole) {
        given.ofGames = said.ofGames;
    }

    if ((whole || kind === "buttons") && said.buttons && typeof said.buttons === "object") {
        buttons = said.buttons;
        given.buttons = {
            height: buttons.height,
            gap: buttons.gap,
            align: buttons.align,
            picture: beside(buttons.picture),
            pictureLit: beside(buttons.pictureLit),
            colour: buttons.colour,
            opacity: buttons.opacity,
            edge: buttons.edge
        };
        wearingWhatTheLettersAndTheRingWore(given.buttons, buttons);
    }

    if (whole || kind === "buttons") {
        given.words = said.words;
        given.gamesButtons = said.gamesButtons;
    }

    if (whole || kind === "small-buttons") {
        given.corner = said.corner;
    }

    if (whole || kind === "icons") {
        given.smallButtons = said.smallButtons;
    }

    if (whole) {
        given.windowButtons = said.windowButtons;
        given.groups = said.groups;
    }

    // The small buttons, each picture looked for beside the file. Which of
    // what is said here is taken, what they wear or where they sit, is
    // decided once, below, where it is put into the menu.
    if ((whole || kind === "icons" || kind === "small-buttons") && said.icons && typeof said.icons === "object") {
        given.icons = {};

        for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
            picture = said.icons[ICONS_OF_A_MENU[at].name];

            if (picture && typeof picture === "object") {
                given.icons[ICONS_OF_A_MENU[at].name] = {
                    picture: beside(picture.picture),
                    pictureLit: beside(picture.pictureLit),
                    pictureOff: beside(picture.pictureOff),
                    size: picture.size,
                    left: picture.left,
                    top: picture.top
                };
            }
        }
    }

    if ((whole || kind === "picture") && Object.prototype.toString.call(said.pictures) === "[object Array]") {
        given.pictures = [];

        for (at = 0; at < said.pictures.length && at < 20; at++) {
            picture = said.pictures[at];

            if (picture && typeof picture === "object") {
                picture = wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture);
                given.pictures.push(whole ? picture : forNoOneGame(picture));
            }
        }
    }

    clean = theDesignOf({ design: given }, true);
    now = theDesignOf({ design: theDesignInItsOwnOrder(design || {}) }, true);

    // What is in clean is only what the file's kind is about: given was
    // filled by kind above, and that is the one place a kind is held to.
    if (whole) {
        took = !!(clean.border || clean.video || clean.panel || clean.buttons || clean.corner || clean.windowButtons
            || clean.pictures.length > 0 || clean.headingAlign !== "left" || clean.headingSize > 0 || clean.words || clean.icons || clean.heading || clean.actions || clean.exit || clean.line || clean.list || clean.progress || clean.bar || clean.onAGame || clean.ofGames || clean.smallButtons || clean.gamesButtons || theRowsSay(rows, clean));
        now = clean;
    }

    if (clean.border) {
        now.border = clean.border;
        now.shaped = clean.shaped;
        took = true;
    }

    for (at = 0; at < rows.length; at++) {
        if (rows[at].withIt ? clean.panel || clean.onAGame : aRowSays(rows[at], clean)) {
            now[rows[at].name] = aRowRead(rows[at], clean);
            took = true;
        }
    }

    if (clean.panel || clean.onAGame) {
        now.panel = clean.panel;
        now.headingAlign = clean.headingAlign;
        now.headingSize = clean.headingSize;
        now.heading = clean.heading;
        now.actions = clean.actions;
        now.exit = clean.exit;
        now.line = clean.line;
        now.lineIn = clean.lineIn;
        now.list = clean.list;
        now.listOfAGame = clean.listOfAGame;
        now.bar = clean.bar;

        // The games' screens' small buttons stay where they are, unless the
        // whole menu came: a panel's file does not say where they sit.
        if (clean.onAGame && !whole) {
            clean.onAGame.corner = (now.onAGame || now).corner;
            clean.onAGame.icons = theIconPlaces((now.onAGame || now).icons);
        }

        now.onAGame = clean.onAGame;
        now.progress = clean.progress;
        took = true;
    }

    if (clean.buttons) {
        now.buttons = clean.buttons;
        took = true;
    }

    // A buttons' file says how the games' are as well, or that they are as
    // the others: left as they were, they would be the old buttons' colours
    // among the new.
    if (clean.gamesButtons || clean.buttons) {
        now.gamesButtons = clean.gamesButtons;
        took = true;
    }

    if (clean.words) {
        now.words = clean.words;
        took = true;
    }

    if (clean.smallButtons) {
        now.smallButtons = clean.smallButtons;
        took = true;
    }

    if (clean.corner) {
        now.corner = clean.corner;
        took = true;
    }

    // A set of icons dresses the buttons it has pictures for and leaves
    // each where it sits. The small buttons' own file puts each where it
    // says, or back in the row, and leaves what each wears.
    for (at = 0; !whole && (kind === "icons" || kind === "small-buttons") && at < ICONS_OF_A_MENU.length; at++) {
        picture = clean.icons ? clean.icons[ICONS_OF_A_MENU[at].name] : null;
        buttons = now.icons ? now.icons[ICONS_OF_A_MENU[at].name] : null;

        if (kind === "icons" && picture && picture.picture) {
            now.icons = now.icons || {};
            now.icons[ICONS_OF_A_MENU[at].name] = {
                picture: picture.picture, pictureLit: picture.pictureLit, pictureOff: picture.pictureOff, size: picture.size,
                left: buttons ? buttons.left : undefined, top: buttons ? buttons.top : undefined
            };
            took = true;
        }

        if (kind === "small-buttons" && (picture || clean.corner) && !ICONS_OF_A_MENU[at].ofTheWindow) {
            if (picture || buttons) {
                now.icons = now.icons || {};
                now.icons[ICONS_OF_A_MENU[at].name] = {
                    picture: buttons ? buttons.picture : "", pictureLit: buttons ? buttons.pictureLit : "",
                    pictureOff: buttons ? buttons.pictureOff : "", size: buttons ? buttons.size : 0,
                    left: picture ? picture.left : undefined, top: picture ? picture.top : undefined
                };
            }

            took = took || sitsApart(picture);
        }
    }

    // Tidied once more, so a button left saying nothing is dropped.
    now.icons = theIconsOfTheDesign(now.icons, true);

    // A file of where the small buttons sit is for the whole menu.
    if (kind === "small-buttons" && now.onAGame) {
        now.onAGame.corner = now.corner;
        now.onAGame.icons = theIconPlaces(now.icons);
    }

    for (at = 0; kind === "small-buttons" && now.ofGames && at < now.ofGames.length; at++) {
        now.ofGames[at].corner = now.corner;
        now.ofGames[at].icons = theIconPlaces(now.icons);
    }

    // A picture is added to the ones there are, never in place of them.
    if (kind === "picture") {
        if (clean.pictures.length > 0 && now.pictures.length >= MOST_PICTURES) {
            return { refused: NO_MORE_PICTURES };
        }

        for (at = 0; at < clean.pictures.length && now.pictures.length < MOST_PICTURES; at++) {
            now.pictures.push(clean.pictures[at]);
            took = true;
        }
    }

    if (!took) {
        return { refused: whole ? "That template arranges nothing." : "That file says it is a part of a menu, but the part is not in it." };
    }

    // Every picture the taken part names, for whoever asked to see it is there.
    if ((whole || kind === "border") && clean.border) { files.push(clean.border); }
    if (whole && clean.video) { files.push(clean.video); }

    if ((whole || kind === "buttons") && clean.buttons) {
        if (clean.buttons.picture) { files.push(clean.buttons.picture); }
        if (clean.buttons.pictureLit) { files.push(clean.buttons.pictureLit); }
    }

    if (whole || kind === "picture") {
        for (at = 0; at < clean.pictures.length; at++) {
            files.push(clean.pictures[at].file);
        }
    }

    // Only of a kind that dresses them: the small buttons' own file takes no picture.
    for (at = 0; (whole || kind === "icons") && clean.icons && at < ICONS_OF_A_MENU.length; at++) {
        picture = clean.icons[ICONS_OF_A_MENU[at].name];

        if (picture && picture.picture) {
            files.push(picture.picture);
            if (picture.pictureLit) { files.push(picture.pictureLit); }
            if (picture.pictureOff) { files.push(picture.pictureOff); }
        }
    }

    return { design: now, kind: kind, files: files };
}

