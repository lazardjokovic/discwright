// ------------------------------------------- a background for each game

// One game's own background, over the menu's: a picture for that game that
// fills the menu, put under its other pictures. Nothing new on the disc, so
// everything a picture can do it can do, dragged and stretched included.
//
// xniwo, discwright#98, 20 December 2026, asked for a different background
// on each game. It could be put together from Add a picture, One game, Fill
// the menu and Back, which nobody would find.

function aPictureFillsTheMenu(picture) {
    return picture.onTop !== true && picture.left <= 0 && picture.top <= 0
        && picture.left + picture.width >= STAGE_WIDE && picture.top + picture.height >= STAGE_HIGH;
}

// Which picture is one game's background, or -1.
function theBackgroundOfAGame(design, game) {
    for (var at = 0; at < design.pictures.length; at++) {
        if (theGameAPictureIsFor(design.pictures[at]) === game && aPictureFillsTheMenu(design.pictures[at])) {
            return at;
        }
    }

    return -1;
}

// Where a new one goes: over whatever fills every game's screen already, or
// it would never be seen, and under everything else.
function whereAGamesBackgroundGoes(design) {
    for (var at = design.pictures.length - 1; at >= 0; at--) {
        if (design.pictures[at].shownOn !== "list" && theGameAPictureIsFor(design.pictures[at]) === "" && aPictureFillsTheMenu(design.pictures[at])) {
            return at + 1;
        }
    }

    return 0;
}

// One put on, or put in the place of the one there was. Which it became.
function aGameGivenABackground(design, game, file, box) {
    var at = theBackgroundOfAGame(design, game), last = design.pictures.length;

    if (at < 0) {
        at = whereAGamesBackgroundGoes(design);
        design.pictures.push({ file: file, shownOn: "game", game: game });
        aPictureMovedInTheOrder(design, last, at);
    }

    design.pictures[at].file = file;
    edPutABox(design.pictures[at], box);
    return at;
}

function edTheGameInSight() {
    return !DISC.games ? "" : theNameAGameIsKnownBy(DISC.games[edTheGameShown()]);
}

// The row under the menu's own background. A disc of one game has one
// background, so it is not asked there.
function edThisGamesBackgroundsRow() {
    var has;

    if (!DISC.games || DISC.games.length < 2) {
        return "";
    }

    if (theScreenShowing() === "chooserScreen") {
        return "<div class=\"edNote\">Each game can have a background of its own: go to its screen and choose one here.</div>";
    }

    has = theBackgroundOfAGame(theDesign(), edTheGameInSight());

    return "<div class=\"edRow edSizes edBehindIt\"><label>This game's</label>" + edB(has >= 0 ? "Another..." : "Choose a picture...", "edChooseThisGamesBackground()")
        + (has >= 0 ? edB("Take it off", "edTakeOffPicture(" + has + ")") : "") + "</div>";
}

function edChooseThisGamesBackground() {
    var game = edTheGameInSight();

    if (theBackgroundOfAGame(theDesign(), game) < 0 && edThereIsNoRoomForAPicture()) {
        return;
    }

    edAskForACheckedPicture(function (file) {
        edWithItsOwnSize(file, function (wide, high) {
            var at;

            if (theBackgroundOfAGame(theDesign(), game) < 0 && edThereIsNoRoomForAPicture()) {
                return;
            }

            edDo(function (design) { at = aGameGivenABackground(design, game, file, aPictureCovering(wide, high)); });
            edChoose("picture" + at);
        });
    });
}
